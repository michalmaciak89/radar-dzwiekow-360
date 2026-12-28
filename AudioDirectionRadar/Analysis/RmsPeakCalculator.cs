// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Computes RMS and absolute peak over a block of mono samples. Allocation free
/// and side-effect free so it is safe to call on the capture thread. See
/// specification §8 (Ambient pipeline) and §11 (unit tested).
/// </summary>
public static class RmsPeakCalculator
{
    /// <summary>
    /// Computes root-mean-square energy of <paramref name="samples"/>. Returns 0
    /// for an empty span.
    /// </summary>
    public static float Rms(ReadOnlySpan<float> samples)
    {
        if (samples.Length == 0)
            return 0f;

        double sumSquares = 0d;
        for (int i = 0; i < samples.Length; i++)
        {
            float s = samples[i];
            sumSquares += s * (double)s;
        }
        return (float)Math.Sqrt(sumSquares / samples.Length);
    }

    /// <summary>Returns the maximum absolute sample value in the span.</summary>
    public static float Peak(ReadOnlySpan<float> samples)
    {
        float peak = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float a = Math.Abs(samples[i]);
            if (a > peak)
                peak = a;
        }
        return peak;
    }

    /// <summary>
    /// Computes RMS and peak in a single pass. Cheaper than calling both when you
    /// need both, which the ambient pipeline does every frame.
    /// </summary>
    public static void Compute(ReadOnlySpan<float> samples, out float rms, out float peak)
    {
        if (samples.Length == 0)
        {
            rms = 0f;
            peak = 0f;
            return;
        }

        double sumSquares = 0d;
        float p = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float s = samples[i];
            sumSquares += s * (double)s;
            float a = Math.Abs(s);
            if (a > p)
                p = a;
        }
        rms = (float)Math.Sqrt(sumSquares / samples.Length);
        peak = p;
    }
}
