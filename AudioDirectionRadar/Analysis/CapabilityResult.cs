// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;

namespace AudioDirectionRadar.Analysis;

/// <summary>Confidence level attached to a capability verdict.</summary>
public enum CapabilityConfidence
{
    Low,
    Medium,
    High
}

/// <summary>
/// The outcome of the Capability Test (specification §6): not just what the
/// endpoint <i>reports</i>, but what the captured stream actually <i>is</i>,
/// together with a recommended radar mode and a confidence level.
/// </summary>
public sealed class CapabilityResult
{
    public InputTopology RecommendedTopology { get; init; }
    public CapabilityConfidence Confidence { get; init; }

    /// <summary>One-line verdict shown to the user.</summary>
    public string Verdict { get; init; } = string.Empty;

    public string Summary => Verdict + " Pewność oceny " + (Confidence switch
    {
        CapabilityConfidence.High => "wysoka.",
        CapabilityConfidence.Medium => "średnia.",
        _ => "niska."
    });

    /// <summary>Actionable recommendation (e.g. how to improve the configuration).</summary>
    public string Recommendation { get; init; } = string.Empty;

    /// <summary>True when discrete surround channels carried independent energy.</summary>
    public bool SurroundChannelsActive { get; init; }

    /// <summary>True when channel pairs looked independent (real surround).</summary>
    public bool ChannelsIndependent { get; init; }

    /// <summary>Highest measured pairwise correlation (1.0 ≈ duplicated channels).</summary>
    public double MaxPairCorrelation { get; init; }

    /// <summary>RMS per channel measured during the test.</summary>
    public IReadOnlyList<float> ChannelRms { get; init; } = Array.Empty<float>();

    /// <summary>
    /// True when the endpoint collapsed to 2ch in a way consistent with an active
    /// spatial-sound stack (Windows Sonic / Dolby Atmos), which is mutually
    /// exclusive with discrete surround capture (specification §6).
    /// </summary>
    public bool PossibleSpatialSoundConflict { get; init; }
}
