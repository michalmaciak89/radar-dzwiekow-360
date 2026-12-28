// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Overlay;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Directional analyzer for true multi-channel surround (5.1 / 7.1). Emits one
/// radar direction per present speaker position, each with its own intensity —
/// it never collapses to a single "loudest" direction (specification §8). LFE is
/// ignored. Works for any surround layout because it iterates the positions the
/// <see cref="ChannelLayout"/> actually reports.
/// </summary>
public sealed class SurroundAnalyzer : DirectionalAnalyzerBase
{
    // Front and rear trios get the phantom-centre collapse; the remaining
    // positions map straight to their canonical angle. Sides are never collapsed
    // (a symmetric left/right side pair has no single meaningful angle).
    private static readonly SpeakerPosition[] OtherPositions =
    {
        SpeakerPosition.SideLeft,
        SpeakerPosition.SideRight,
        SpeakerPosition.FrontLeftOfCenter,
        SpeakerPosition.FrontRightOfCenter
    };

    // FL/FR are treated as a balanced (phantom-centre) pair when their levels are
    // within this relative difference of each other.
    private const float SymmetryTolerance = 0.35f;

    private readonly string _modeName;

    public SurroundAnalyzer(ChannelLayout layout, int sampleRate, int maxBlock, AnalysisParameters parameters)
        : base(layout, sampleRate, maxBlock, parameters)
    {
        // Name the mode after the discrete channel count so the overlay shows
        // "7.1" vs "5.1" honestly.
        bool has71 = layout.Has(SpeakerPosition.SideLeft) && layout.Has(SpeakerPosition.SideRight)
                     && layout.Has(SpeakerPosition.BackLeft) && layout.Has(SpeakerPosition.BackRight);
        _modeName = has71 ? "7.1" : "5.1";
    }

    public override string ModeName => _modeName;

    public override void Analyze(AudioFrame frame, RadarSnapshot output)
    {
        ComputeChannelEnergies(frame);

        output.BeginDirections();

        if (CurrentParameters.InterpolateDirection)
        {
            // Interpolation supersedes the fixed-angle emission and the separate
            // FRONT/REAR collapse: clustering a balanced front pair already yields a
            // single phantom-centre marker at 0°/180°.
            EmitInterpolated(output);
        }
        else
        {
            bool collapse = CurrentParameters.CollapseSymmetricFront;

            // Front trio (FL/FR + FC) → FRONT at 0° when balanced.
            EmitGroup(output, SpeakerPosition.FrontLeft, SpeakerPosition.FrontRight,
                SpeakerPosition.FrontCenter, centreAngle: 0, collapse);

            // Rear trio (BL/BR + BC) → REAR at 180° when balanced.
            EmitGroup(output, SpeakerPosition.BackLeft, SpeakerPosition.BackRight,
                SpeakerPosition.BackCenter, centreAngle: 180, collapse);

            foreach (var position in OtherPositions)
            {
                int index = Layout.IndexOf(position);
                if (index < 0)
                    continue;

                float intensity = IntensityFor(index);
                if (intensity <= 0f)
                    continue;

                output.AddDirection(new DirectionIntensity(SpeakerAngles[position], intensity, position));
            }
        }

        output.ModeName = _modeName;
        output.Warning = null;
        PublishChannelMetrics(output);
    }

    /// <summary>
    /// Assigns each placeable (non-LFE) channel to its zone (FRONT/REAR/SIDE) and
    /// emits one interpolated marker per active zone. The front and rear trios always
    /// merge into a single coherent marker — even when sides are active — while the
    /// angle still interpolates smoothly within the zone.
    /// </summary>
    private void EmitInterpolated(RadarSnapshot output)
    {
        BeginZones();
        for (int ch = 0; ch < Layout.ChannelCount; ch++)
        {
            var pos = Layout.IndexToPosition[ch];
            if (pos == SpeakerPosition.None || pos == SpeakerPosition.LowFrequency)
                continue;
            if (!SpeakerAngles.TryGetValue(pos, out double angle))
                continue;
            AddZoneCandidate(angle, IntensityFor(ch), pos);
        }
        EmitZonal(output);
    }

    /// <summary>
    /// Emits a left/right pair plus its centre. When the pair is balanced (and
    /// collapse is enabled) it is merged into a single phantom-centre indicator at
    /// <paramref name="centreAngle"/>; otherwise each present channel is emitted at
    /// its own angle. This is what turns "directly ahead/behind" and centred,
    /// non-positional sounds into one clean FRONT/REAR marker instead of two
    /// diagonal wedges.
    /// </summary>
    private void EmitGroup(RadarSnapshot output, SpeakerPosition left, SpeakerPosition right,
        SpeakerPosition centre, double centreAngle, bool collapse)
    {
        float l = IntensityFor(Layout.IndexOf(left));
        float r = IntensityFor(Layout.IndexOf(right));
        float c = IntensityFor(Layout.IndexOf(centre));

        bool balanced = collapse && l > 0f && r > 0f
                        && Math.Abs(l - r) <= SymmetryTolerance * (l + r);

        if (balanced)
        {
            float merged = Math.Max(Math.Max(l, r), c);
            output.AddDirection(new DirectionIntensity(centreAngle, merged, centre));
            return;
        }

        if (c > 0f)
            output.AddDirection(new DirectionIntensity(centreAngle, c, centre));
        if (l > 0f)
            output.AddDirection(new DirectionIntensity(SpeakerAngles[left], l, left));
        if (r > 0f)
            output.AddDirection(new DirectionIntensity(SpeakerAngles[right], r, right));
    }
}
