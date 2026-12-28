// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Overlay;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Directional analyzer for a 2-channel endpoint. Left channel drives left-side
/// activity, right drives right-side; when both are similar a subtle front
/// indicator is shown. It deliberately does <b>not</b> fake full 360° placement
/// and always reports the stereo limitation warning (specification §8).
/// </summary>
public sealed class StereoAnalyzer : DirectionalAnalyzerBase
{
    private const string StereoWarning =
        "Stereo · tylko lewo/prawo";

    // Radar angles for the stereo presentation.
    internal const double LeftAngle = 270;
    internal const double RightAngle = 90;
    private const double FrontAngle = 0;

    private readonly int _leftIndex;
    private readonly int _rightIndex;

    public StereoAnalyzer(ChannelLayout layout, int sampleRate, int maxBlock, AnalysisParameters parameters)
        : base(layout, sampleRate, maxBlock, parameters)
    {
        // Prefer the mask-derived front-left/right; fall back to channels 0/1.
        _leftIndex = layout.Has(SpeakerPosition.FrontLeft) ? layout.IndexOf(SpeakerPosition.FrontLeft) : 0;
        _rightIndex = layout.Has(SpeakerPosition.FrontRight) ? layout.IndexOf(SpeakerPosition.FrontRight)
                                                             : Math.Min(1, layout.ChannelCount - 1);
    }

    public override string ModeName => "Stereo";

    public override void Analyze(AudioFrame frame, RadarSnapshot output)
    {
        ComputeChannelEnergies(frame);

        float left = IntensityFor(_leftIndex);
        float right = IntensityFor(_rightIndex);

        output.BeginDirections();
        if (left > 0f)
            output.AddDirection(new DirectionIntensity(LeftAngle, left, SpeakerPosition.FrontLeft));
        if (right > 0f)
            output.AddDirection(new DirectionIntensity(RightAngle, right, SpeakerPosition.FrontRight));

        // When both sides are present and roughly balanced, show a soft centre
        // cue — a phantom-centre approximation, never a real front channel.
        if (left > 0f && right > 0f)
        {
            float balance = 1f - Math.Abs(left - right) / Math.Max(left + right, 1e-4f);
            float centre = Math.Min(left, right) * balance;
            if (centre > 0f)
                output.AddDirection(new DirectionIntensity(FrontAngle, centre, SpeakerPosition.FrontCenter));
        }

        output.ModeName = "Stereo";
        output.Warning = StereoWarning;
        PublishChannelMetrics(output);
    }
}
