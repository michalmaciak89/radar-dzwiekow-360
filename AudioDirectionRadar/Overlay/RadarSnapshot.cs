// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;

namespace AudioDirectionRadar.Overlay;

/// <summary>One detected occurrence of the target sound: where and how confident.</summary>
public readonly record struct TargetMarker(double AngleDegrees, double Confidence);

/// <summary>
/// Klatka radaru. Producent i każdy czytelnik mają osobne bufory.
/// </summary>
public sealed class RadarSnapshot
{
    /// <summary>Maximum number of directions this snapshot can hold.</summary>
    public const int MaxDirections = 8;

    /// <summary>Maximum number of simultaneous target markers this snapshot can hold.</summary>
    public const int MaxTargets = 8;

    private readonly DirectionIntensity[] _directions = new DirectionIntensity[MaxDirections];
    private readonly TargetMarker[] _targets = new TargetMarker[MaxTargets];
    private readonly float[] _channelRms;
    private readonly float[] _channelPeak;

    public RadarSnapshot(int maxChannels)
    {
        _channelRms = new float[maxChannels];
        _channelPeak = new float[maxChannels];
    }

    /// <summary>Number of valid entries in <see cref="Directions"/>.</summary>
    public int DirectionCount { get; private set; }

    /// <summary>The active directions for this frame.</summary>
    public ReadOnlySpan<DirectionIntensity> Directions => _directions.AsSpan(0, DirectionCount);

    /// <summary>Per-channel RMS for diagnostics. Length = channel count.</summary>
    public ReadOnlySpan<float> ChannelRms => _channelRms.AsSpan(0, ChannelCount);

    /// <summary>Per-channel peak for diagnostics. Length = channel count.</summary>
    public ReadOnlySpan<float> ChannelPeak => _channelPeak.AsSpan(0, ChannelCount);

    public int ChannelCount { get; private set; }

    /// <summary>Human-readable name of the active mode (e.g. "7.1 Surround").</summary>
    public string ModeName { get; set; } = string.Empty;

    /// <summary>Optional warning shown by the overlay (e.g. stereo limitations).</summary>
    public string? Warning { get; set; }

    /// <summary>True when a loaded target sound is currently matched in any direction.</summary>
    public bool TargetDetected { get; set; }

    /// <summary>Direction of the strongest matched target, degrees (diagnostics/back-compat).</summary>
    public double TargetAngleDegrees { get; set; }

    /// <summary>Match confidence 0..1 for the strongest target match.</summary>
    public double TargetConfidence { get; set; }

    /// <summary>Number of valid entries in <see cref="Targets"/>.</summary>
    public int TargetCount { get; private set; }

    /// <summary>All currently detected target occurrences (one per direction).</summary>
    public ReadOnlySpan<TargetMarker> Targets => _targets.AsSpan(0, TargetCount);

    /// <summary>Clears the target marker list for refilling.</summary>
    public void BeginTargets()
    {
        TargetCount = 0;
        TargetDetected = false;
        TargetAngleDegrees = 0;
        TargetConfidence = 0;
    }

    /// <summary>Appends a target marker and tracks the strongest for back-compat fields.</summary>
    public void AddTarget(in TargetMarker marker)
    {
        if (TargetCount < MaxTargets)
            _targets[TargetCount++] = marker;
        TargetDetected = true;
        if (marker.Confidence > TargetConfidence)
        {
            TargetConfidence = marker.Confidence;
            TargetAngleDegrees = marker.AngleDegrees;
        }
    }

    /// <summary>Monotonic timestamp (ticks) of the snapshot, for the UI to detect staleness.</summary>
    public long TimestampTicks { get; set; }

    internal void CopyFrom(RadarSnapshot source)
    {
        BeginDirections();
        BeginTargets();
        foreach (var direction in source.Directions)
            AddDirection(direction);
        foreach (var marker in source.Targets)
            AddTarget(marker);
        SetChannelMetrics(source.ChannelRms, source.ChannelPeak);
        ModeName = source.ModeName;
        Warning = source.Warning;
        TimestampTicks = source.TimestampTicks;
    }

    /// <summary>Clears the direction list for refilling.</summary>
    public void BeginDirections() => DirectionCount = 0;

    /// <summary>Appends a direction; silently ignores overflow past the fixed cap.</summary>
    public void AddDirection(in DirectionIntensity direction)
    {
        if (DirectionCount < MaxDirections)
            _directions[DirectionCount++] = direction;
    }

    /// <summary>Sets the per-channel diagnostic values for this frame.</summary>
    public void SetChannelMetrics(ReadOnlySpan<float> rms, ReadOnlySpan<float> peak)
    {
        ChannelCount = Math.Min(Math.Min(rms.Length, peak.Length), _channelRms.Length);
        rms[..ChannelCount].CopyTo(_channelRms);
        peak[..ChannelCount].CopyTo(_channelPeak);
    }
}
