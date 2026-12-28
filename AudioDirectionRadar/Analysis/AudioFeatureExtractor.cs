// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using NAudio.Dsp;

namespace AudioDirectionRadar.Analysis;

/// <summary>
/// Turns a window of mono samples into a compact spectral feature vector:
/// Hann-windowed FFT magnitudes summed into log-spaced bands, log-compressed and
/// L2-normalised. The normalisation makes the feature level-invariant, so a
/// target sound matches whether it is loud or quiet in the mix. Used by
/// <see cref="TargetSoundDetector"/> (specification §8). Reuses its buffers, so
/// repeated calls do not allocate.
/// </summary>
public sealed class AudioFeatureExtractor
{
    private readonly int _fftSize;
    private readonly int _m; // log2(fftSize)
    private readonly int _bandCount;
    private readonly int[] _bandStartBin;
    private readonly int[] _bandEndBin;
    private readonly float[] _window;
    private readonly Complex[] _fft;

    public int FftSize => _fftSize;
    public int BandCount => _bandCount;

    public AudioFeatureExtractor(int sampleRate, int fftSize = 1024, int bandCount = 24)
    {
        if ((fftSize & (fftSize - 1)) != 0)
            throw new ArgumentException("Rozmiar FFT musi być potęgą dwójki.", nameof(fftSize));

        _fftSize = fftSize;
        _m = (int)Math.Log2(fftSize);
        _bandCount = bandCount;
        _fft = new Complex[fftSize];

        // Pre-computed Hann window.
        _window = new float[fftSize];
        for (int i = 0; i < fftSize; i++)
            _window[i] = (float)(0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / (fftSize - 1))));

        // Log-spaced band edges between ~80 Hz and Nyquist.
        _bandStartBin = new int[bandCount];
        _bandEndBin = new int[bandCount];
        int nyquistBin = fftSize / 2;
        double minHz = 80.0;
        double maxHz = sampleRate / 2.0;
        double logMin = Math.Log(minHz);
        double logMax = Math.Log(maxHz);
        for (int b = 0; b < bandCount; b++)
        {
            double lo = Math.Exp(logMin + (logMax - logMin) * b / bandCount);
            double hi = Math.Exp(logMin + (logMax - logMin) * (b + 1) / bandCount);
            _bandStartBin[b] = Math.Clamp((int)(lo / maxHz * nyquistBin), 1, nyquistBin - 1);
            _bandEndBin[b] = Math.Clamp((int)(hi / maxHz * nyquistBin), _bandStartBin[b] + 1, nyquistBin);
        }
    }

    /// <summary>
    /// Extracts the feature vector for one window. <paramref name="window"/> must
    /// be exactly <see cref="FftSize"/> samples; <paramref name="features"/> must
    /// be at least <see cref="BandCount"/> long. Returns the window's RMS so the
    /// caller can gate out silence before comparing features.
    /// </summary>
    public float Extract(ReadOnlySpan<float> window, Span<float> features) => Extract(window, features, 0f);

    /// <summary>Skips the FFT and clears the feature bands below the given RMS.</summary>
    public float Extract(ReadOnlySpan<float> window, Span<float> features, float minimumRms)
    {
        if (window.Length < _fftSize)
            throw new ArgumentException("Okno jest krótsze od rozmiaru FFT.", nameof(window));

        double sumSq = 0d;
        for (int i = 0; i < _fftSize; i++)
        {
            float s = window[i];
            sumSq += s * (double)s;
            _fft[i].X = s * _window[i];
            _fft[i].Y = 0f;
        }
        float rms = (float)Math.Sqrt(sumSq / _fftSize);
        if (rms < minimumRms)
        {
            features[.._bandCount].Clear();
            return rms;
        }

        FastFourierTransform.FFT(true, _m, _fft);

        double norm = 0d;
        for (int b = 0; b < _bandCount; b++)
        {
            double energy = 0d;
            for (int bin = _bandStartBin[b]; bin < _bandEndBin[b]; bin++)
            {
                float re = _fft[bin].X;
                float im = _fft[bin].Y;
                energy += re * (double)re + im * (double)im;
            }
            // Log compression mirrors perceived loudness and tames dynamic range.
            float value = (float)Math.Log(1.0 + energy);
            features[b] = value;
            norm += value * (double)value;
        }

        // L2-normalise so the comparison is amplitude-invariant.
        norm = Math.Sqrt(norm);
        if (norm > 1e-9)
        {
            float inv = (float)(1.0 / norm);
            for (int b = 0; b < _bandCount; b++)
                features[b] *= inv;
        }

        return rms;
    }
}
