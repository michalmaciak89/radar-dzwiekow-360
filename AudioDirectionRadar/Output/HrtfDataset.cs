// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;

namespace AudioDirectionRadar.Output;

/// <summary>
/// Per-direction binaural cues. Near/far ear delay (samples), per-ear gain and
/// whether the far ear is head-shadowed.
/// </summary>
public readonly record struct HrtfCue(
    int LeftDelaySamples,
    int RightDelaySamples,
    float LeftGain,
    float RightGain,
    bool LeftShadowed,
    bool RightShadowed);

/// <summary>
/// A compact, parametric HRTF model. Rather than ship a large measured impulse
/// dataset (MIT KEMAR / CIPIC), it derives the dominant binaural cues —
/// interaural time difference (Woodworth's spherical-head formula), interaural
/// level difference, and contralateral head-shadow — from a speaker's azimuth.
/// This is a genuine, audible binaural panner; a measured dataset can later be
/// dropped in behind the same <see cref="GetCue"/> contract (specification §7,
/// §9, Tryb A).
/// </summary>
public sealed class HrtfDataset
{
    private const double HeadRadiusMeters = 0.0875;
    private const double SpeedOfSound = 343.0;

    private readonly int _sampleRate;

    public HrtfDataset(int sampleRate) => _sampleRate = sampleRate;

    /// <summary>
    /// Maksymalna różnica czasu dotarcia dźwięku dla kąta bocznego 90°.
    /// </summary>
    public int MaxDelaySamples =>
        (int)Math.Ceiling(HeadRadiusMeters / SpeedOfSound * (Math.PI / 2 + 1) * _sampleRate) + 2;

    /// <summary>Wyznacza opóźnienie i poziom sygnału dla obu uszu.</summary>
    public HrtfCue GetCue(double radarAngleDegrees)
    {
        // Convert the 0..360 clockwise radar angle to azimuth in [-180,180],
        // positive to the right of the listener.
        double azimuth = radarAngleDegrees > 180 ? radarAngleDegrees - 360 : radarAngleDegrees;
        double azRad = azimuth * Math.PI / 180.0;

        // Woodworth ITD: (r/c)(θ + sinθ) for the lateral angle magnitude.
        // Przód i tył mają ten sam kąt boczny. Na osi środkowej oba uszy
        // muszą otrzymać identyczny sygnał, również bez filtra cienia głowy.
        double lateral = Math.Min(Math.Abs(azRad), Math.PI - Math.Abs(azRad));
        if (lateral < 1e-8)
            return new HrtfCue(0, 0, 1, 1, false, false);
        double itdSeconds = HeadRadiusMeters / SpeedOfSound * (lateral + Math.Sin(lateral));
        int itdSamples = (int)Math.Round(itdSeconds * _sampleRate);

        // ILD: the far ear is attenuated with increasing lateral angle.
        float farGain = (float)(1.0 - 0.45 * Math.Sin(lateral));

        if (azimuth >= 0)
        {
            // Source on the right: right ear is near, left ear is far/shadowed.
            return new HrtfCue(
                LeftDelaySamples: itdSamples,
                RightDelaySamples: 0,
                LeftGain: farGain,
                RightGain: 1f,
                LeftShadowed: true,
                RightShadowed: false);
        }

        // Source on the left: left ear near, right ear far/shadowed.
        return new HrtfCue(
            LeftDelaySamples: 0,
            RightDelaySamples: itdSamples,
            LeftGain: 1f,
            RightGain: farGain,
            LeftShadowed: false,
            RightShadowed: true);
    }

    /// <summary>
    /// Radar angle (degrees clockwise from front) for a speaker position, for the
    /// binaural panner. Returns NaN for positions that should not be spatialised.
    /// </summary>
    public static double AngleForPosition(SpeakerPosition position) => position switch
    {
        SpeakerPosition.FrontCenter => 0,
        SpeakerPosition.FrontRight => 45,
        SpeakerPosition.FrontRightOfCenter => 22.5,
        SpeakerPosition.SideRight => 90,
        SpeakerPosition.BackRight => 135,
        SpeakerPosition.BackCenter => 180,
        SpeakerPosition.BackLeft => 225,
        SpeakerPosition.SideLeft => 270,
        SpeakerPosition.FrontLeftOfCenter => 337.5,
        SpeakerPosition.FrontLeft => 315,
        _ => double.NaN
    };
}
