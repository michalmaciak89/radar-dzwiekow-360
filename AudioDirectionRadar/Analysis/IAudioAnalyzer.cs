// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Overlay;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Tunable parameters shared by the directional analyzers, sourced from user
/// settings. The engine applies complete parameter sets between blocks.
/// </summary>
public readonly record struct AnalysisParameters(
    float Sensitivity,
    float NoiseGate,
    float SmoothingAttack,
    float SmoothingRelease,
    int BandLowHz,
    int BandHighHz,
    float NormalizationReference,
    bool CollapseSymmetricFront,
    bool InterpolateDirection,
    float Contrast)
{
    /// <summary>Reasonable defaults tuned for footstep-band visualisation.</summary>
    public static AnalysisParameters Default => new(
        Sensitivity: 1.0f,
        NoiseGate: 0.0025f,
        SmoothingAttack: 0.6f,
        SmoothingRelease: 0.12f,
        BandLowHz: 150,
        BandHighHz: 2500,
        NormalizationReference: 0.05f,
        CollapseSymmetricFront: true,
        InterpolateDirection: false,
        Contrast: 0.7f);
}

/// <summary>
/// Analyzes one <see cref="AudioFrame"/> and writes the result into a
/// pre-allocated <see cref="RadarSnapshot"/>. Implementations run on the capture
/// thread and must not allocate on the hot path (specification §5).
/// </summary>
public interface IAudioAnalyzer : IDisposable
{
    /// <summary>Human-readable mode name shown in the overlay.</summary>
    string ModeName { get; }

    /// <summary>Applies updated user parameters (e.g. when settings change).</summary>
    void UpdateParameters(AnalysisParameters parameters);

    /// <summary>Analyzes a frame and fills <paramref name="output"/> in place.</summary>
    void Analyze(AudioFrame frame, RadarSnapshot output);

    /// <summary>Clears all internal smoothing/filter state.</summary>
    void Reset();
}
