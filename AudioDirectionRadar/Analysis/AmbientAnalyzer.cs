// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Overlay;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Generic ambient analyzer for channel counts that do not match the well-known
/// stereo/5.1/7.1 layouts (specification §1: "Radar generyczny"). Channels with a
/// known speaker position use its canonical angle; any remaining channels are
/// spread evenly around the circle so every channel still has a place on the
/// radar. Same band-pass → RMS → gate → EMA → normalise pipeline as the others.
/// </summary>
public sealed class AmbientAnalyzer : DirectionalAnalyzerBase
{
    private readonly double[] _anglePerChannel;

    public AmbientAnalyzer(ChannelLayout layout, int sampleRate, int maxBlock, AnalysisParameters parameters)
        : base(layout, sampleRate, maxBlock, parameters)
    {
        _anglePerChannel = new double[layout.ChannelCount];

        // Channels we cannot place by position get an even slice of the circle.
        int unknownCount = 0;
        for (int i = 0; i < layout.ChannelCount; i++)
        {
            var pos = layout.IndexToPosition[i];
            if (pos == SpeakerPosition.LowFrequency)
                _anglePerChannel[i] = double.NaN; // LFE — never drawn.
            else if (pos != SpeakerPosition.None && SpeakerAngles.ContainsKey(pos))
                _anglePerChannel[i] = SpeakerAngles[pos];
            else
                unknownCount++;
        }

        if (unknownCount > 0)
        {
            int placed = 0;
            for (int i = 0; i < layout.ChannelCount; i++)
            {
                var pos = layout.IndexToPosition[i];
                bool known = pos == SpeakerPosition.LowFrequency ||
                             (pos != SpeakerPosition.None && SpeakerAngles.ContainsKey(pos));
                if (!known)
                {
                    _anglePerChannel[i] = 360.0 * placed / unknownCount;
                    placed++;
                }
            }
        }
    }

    public override string ModeName => $"Układ ogólny · {Layout.ChannelCount} kan.";

    public override void Analyze(AudioFrame frame, RadarSnapshot output)
    {
        ComputeChannelEnergies(frame);

        output.BeginDirections();

        bool interpolate = CurrentParameters.InterpolateDirection;
        if (interpolate)
            BeginCandidates();

        for (int ch = 0; ch < Layout.ChannelCount; ch++)
        {
            double angle = _anglePerChannel[ch];
            if (double.IsNaN(angle))
                continue; // skip LFE

            float intensity = IntensityFor(ch);
            if (intensity <= 0f)
                continue;

            if (interpolate)
                AddCandidate(angle, intensity, Layout.IndexToPosition[ch]);
            else
                output.AddDirection(new DirectionIntensity(angle, intensity, Layout.IndexToPosition[ch]));
        }

        if (interpolate)
            EmitClustered(output);

        output.ModeName = ModeName;
        output.Warning = "Kierunki przybliżone";
        PublishChannelMetrics(output);
    }
}
