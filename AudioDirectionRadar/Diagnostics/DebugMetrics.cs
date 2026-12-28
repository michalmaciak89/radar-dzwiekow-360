// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.Diagnostics;
using System.Threading;

namespace AudioDirectionRadar.Diagnostics;

/// <summary>
/// Lightweight, thread-safe counters surfaced in the diagnostics panel
/// (specification §10). Written from the capture and render threads with
/// interlocked/volatile operations so reading them never blocks audio.
/// </summary>
public sealed class DebugMetrics
{
    private long _buffersProcessed;
    private long _bufferWindowStart;
    private long _bufferWindowCount;
    private double _buffersPerSecond;
    private double _captureLatencyMs;
    private double _renderFps;

    public DebugMetrics()
    {
        _bufferWindowStart = Stopwatch.GetTimestamp();
    }

    /// <summary>Total audio buffers processed since start.</summary>
    public long BuffersProcessed => Interlocked.Read(ref _buffersProcessed);

    /// <summary>Smoothed audio buffers processed per second.</summary>
    public double BuffersPerSecond => Volatile.Read(ref _buffersPerSecond);

    /// <summary>Approximate capture latency in milliseconds (block duration).</summary>
    public double CaptureLatencyMs => Volatile.Read(ref _captureLatencyMs);

    /// <summary>Current overlay render rate.</summary>
    public double RenderFps => Volatile.Read(ref _renderFps);

    /// <summary>Records one processed audio buffer of the given duration.</summary>
    public void RecordBuffer(double blockMs)
    {
        Interlocked.Increment(ref _buffersProcessed);
        Volatile.Write(ref _captureLatencyMs, blockMs);

        long now = Stopwatch.GetTimestamp();
        long count = Interlocked.Increment(ref _bufferWindowCount);
        double elapsed = (now - Volatile.Read(ref _bufferWindowStart)) / (double)Stopwatch.Frequency;
        if (elapsed >= 1.0)
        {
            Volatile.Write(ref _buffersPerSecond, count / elapsed);
            Volatile.Write(ref _bufferWindowStart, now);
            Interlocked.Exchange(ref _bufferWindowCount, 0);
        }
    }

    /// <summary>Records the most recent overlay frame rate.</summary>
    public void RecordRenderFps(double fps) => Volatile.Write(ref _renderFps, fps);

    /// <summary>Resets counters (e.g. on device change).</summary>
    public void Reset()
    {
        Interlocked.Exchange(ref _buffersProcessed, 0);
        Interlocked.Exchange(ref _bufferWindowCount, 0);
        Volatile.Write(ref _bufferWindowStart, Stopwatch.GetTimestamp());
        Volatile.Write(ref _buffersPerSecond, 0);
        Volatile.Write(ref _captureLatencyMs, 0);
    }
}
