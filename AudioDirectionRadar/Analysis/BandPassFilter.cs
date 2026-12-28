// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
namespace AudioDirectionRadar.Analysis;

/// <summary>
/// A per-channel band-pass filter (a high-pass biquad cascaded with a low-pass
/// biquad, RBJ cookbook coefficients, Butterworth Q). Applied before computing
/// intensity so the "footstep/gunshot" band dominates the radar instead of raw
/// full-band RMS — this materially improves the signal-to-noise ratio of the
/// footstep radar (specification §8). Allocation free on the hot path.
/// </summary>
public sealed class BandPassFilter
{
    private const double Butterworth = 0.70710678; // Q for a maximally-flat response

    // High-pass stage coefficients (normalised by a0).
    private double _hb0, _hb1, _hb2, _ha1, _ha2;
    // Low-pass stage coefficients (normalised by a0).
    private double _lb0, _lb1, _lb2, _la1, _la2;

    // Transposed Direct-Form II state, per channel, per stage.
    private readonly double[] _hpZ1, _hpZ2, _lpZ1, _lpZ2;

    public int LowHz { get; private set; }
    public int HighHz { get; private set; }

    public BandPassFilter(int channels, int sampleRate, int lowHz = 150, int highHz = 2500)
    {
        _hpZ1 = new double[channels];
        _hpZ2 = new double[channels];
        _lpZ1 = new double[channels];
        _lpZ2 = new double[channels];
        Configure(sampleRate, lowHz, highHz);
    }

    /// <summary>
    /// (Re)computes the filter coefficients for a band. The band is clamped to a
    /// sane range relative to Nyquist so a misconfigured setting cannot blow the
    /// filter up.
    /// </summary>
    public void Configure(int sampleRate, int lowHz, int highHz)
    {
        int nyquist = sampleRate / 2;
        lowHz = Math.Clamp(lowHz, 20, nyquist - 100);
        highHz = Math.Clamp(highHz, lowHz + 50, nyquist - 50);
        LowHz = lowHz;
        HighHz = highHz;

        ComputeHighPass(sampleRate, lowHz);
        ComputeLowPass(sampleRate, highHz);
        Reset();
    }

    private void ComputeHighPass(int sampleRate, int cutoffHz)
    {
        double w0 = 2.0 * Math.PI * cutoffHz / sampleRate;
        double cos = Math.Cos(w0);
        double alpha = Math.Sin(w0) / (2.0 * Butterworth);
        double a0 = 1.0 + alpha;

        _hb0 = (1.0 + cos) / 2.0 / a0;
        _hb1 = -(1.0 + cos) / a0;
        _hb2 = (1.0 + cos) / 2.0 / a0;
        _ha1 = (-2.0 * cos) / a0;
        _ha2 = (1.0 - alpha) / a0;
    }

    private void ComputeLowPass(int sampleRate, int cutoffHz)
    {
        double w0 = 2.0 * Math.PI * cutoffHz / sampleRate;
        double cos = Math.Cos(w0);
        double alpha = Math.Sin(w0) / (2.0 * Butterworth);
        double a0 = 1.0 + alpha;

        _lb0 = (1.0 - cos) / 2.0 / a0;
        _lb1 = (1.0 - cos) / a0;
        _lb2 = (1.0 - cos) / 2.0 / a0;
        _la1 = (-2.0 * cos) / a0;
        _la2 = (1.0 - alpha) / a0;
    }

    /// <summary>
    /// Filters <paramref name="count"/> samples from <paramref name="source"/>
    /// of one channel into <paramref name="destination"/>. Source and destination
    /// may be the same span (in-place). State is preserved between calls so the
    /// filter is continuous across blocks.
    /// </summary>
    public void Process(int channel, ReadOnlySpan<float> source, Span<float> destination, int count)
    {
        double hz1 = _hpZ1[channel], hz2 = _hpZ2[channel];
        double lz1 = _lpZ1[channel], lz2 = _lpZ2[channel];

        for (int i = 0; i < count; i++)
        {
            double x = source[i];

            // High-pass stage.
            double yh = _hb0 * x + hz1;
            hz1 = _hb1 * x - _ha1 * yh + hz2;
            hz2 = _hb2 * x - _ha2 * yh;

            // Low-pass stage (fed from the high-pass output).
            double yl = _lb0 * yh + lz1;
            lz1 = _lb1 * yh - _la1 * yl + lz2;
            lz2 = _lb2 * yh - _la2 * yl;

            destination[i] = (float)yl;
        }

        _hpZ1[channel] = hz1; _hpZ2[channel] = hz2;
        _lpZ1[channel] = lz1; _lpZ2[channel] = lz2;
    }

    /// <summary>Clears all filter state (e.g. on device/format change).</summary>
    public void Reset()
    {
        Array.Clear(_hpZ1); Array.Clear(_hpZ2);
        Array.Clear(_lpZ1); Array.Clear(_lpZ2);
    }
}
