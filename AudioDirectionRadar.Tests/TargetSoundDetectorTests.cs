// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using AudioDirectionRadar.Analysis;
using NAudio.Wave;
using Xunit;

namespace AudioDirectionRadar.Tests;

public class TargetSoundDetectorTests
{
    private const int SampleRate = 48000;

    private static float[] MakeTone(int samples)
    {
        // A harmonically rich tone so the spectral fingerprint is meaningful.
        var data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            double t = i / (double)SampleRate;
            data[i] = (float)(0.4 * Math.Sin(2 * Math.PI * 440 * t)
                            + 0.25 * Math.Sin(2 * Math.PI * 880 * t)
                            + 0.15 * Math.Sin(2 * Math.PI * 1320 * t));
        }
        return data;
    }

    private static string WriteWav(float[] mono)
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".wav");
        using var writer = new WaveFileWriter(path, new WaveFormat(SampleRate, 16, 1));
        foreach (float s in mono)
            writer.WriteSample(s);
        return path;
    }

    private static float MaxSimilarity(TargetSoundDetector detector, float[] mono)
    {
        detector.Reset();
        float max = 0f;
        int pos = 0;
        const int chunk = 1024;
        while (pos < mono.Length)
        {
            int len = Math.Min(chunk, mono.Length - pos);
            detector.ProcessMono(mono.AsSpan(pos, len));
            if (detector.LastSimilarity > max)
                max = detector.LastSimilarity;
            pos += len;
        }
        return max;
    }

    [Fact]
    public void MatchesItself_AndRejectsNoise()
    {
        float[] tone = MakeTone(SampleRate); // 1 second
        string path = WriteWav(tone);
        try
        {
            var detector = new TargetSoundDetector(SampleRate);
            detector.Load(path);
            Assert.True(detector.IsLoaded);

            float matchScore = MaxSimilarity(detector, tone);

            var rng = new Random(1234);
            var noise = new float[SampleRate];
            for (int i = 0; i < noise.Length; i++)
                noise[i] = (float)(rng.NextDouble() * 1.0 - 0.5);
            float noiseScore = MaxSimilarity(detector, noise);

            Assert.True(matchScore > 0.85f, $"self-match too low: {matchScore}");
            Assert.True(noiseScore < matchScore - 0.1f, $"noise not separated: noise={noiseScore}, match={matchScore}");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void StillMatches_WhenOccurrencesOverlapAndShift()
    {
        // One clean instance in the "file"…
        float[] tone = MakeTone(SampleRate / 2);
        string path = WriteWav(tone);
        try
        {
            var detector = new TargetSoundDetector(SampleRate);
            detector.Load(path);

            // …but in the "game" it overlaps itself, shifted by an arbitrary gap.
            int shift = 7000;
            var live = new float[SampleRate];
            for (int i = 0; i < live.Length; i++)
            {
                float a = i < tone.Length ? tone[i] : 0f;
                float b = (i - shift) >= 0 && (i - shift) < tone.Length ? tone[i - shift] : 0f;
                live[i] = a + b;
            }

            float score = MaxSimilarity(detector, live);
            // Spectral-signature matching is timing independent, so overlapping,
            // shifted copies of the same sound still match strongly.
            Assert.True(score > 0.8f, $"overlap/shift match too low: {score}");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void NearSilentChannel_DoesNotMatch_EvenWithIdenticalSpectrum()
    {
        // The feature vector is amplitude-invariant, so a very quiet copy of the
        // target has the same spectral signature and would otherwise score a full
        // match — the source of false markers in "silent" directions. The energy
        // gate must reject it.
        float[] tone = MakeTone(SampleRate);
        string path = WriteWav(tone);
        try
        {
            var detector = new TargetSoundDetector(SampleRate);
            detector.Load(path);

            float loudScore = MaxSimilarity(detector, tone);

            // Scale to ≈ -49 dBFS RMS, below the detector's MinDetectionRms floor.
            var quiet = new float[tone.Length];
            for (int i = 0; i < tone.Length; i++)
                quiet[i] = tone[i] * 0.01f;
            float quietScore = MaxSimilarity(detector, quiet);

            Assert.True(loudScore > 0.85f, $"self-match too low: {loudScore}");
            Assert.True(quietScore < 0.1f, $"near-silent copy should be gated out, got {quietScore}");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void GatedWindowsStillAdvanceHoldAndFade()
    {
        var tone = MakeTone(SampleRate / 4);
        string path = WriteWav(tone);
        try
        {
            using var detector = new TargetSoundDetector(SampleRate) { HoldSeconds = 0.25 };
            detector.Load(path);
            detector.ProcessMono(tone);
            Assert.True(detector.LastDetected);

            detector.ProcessMono(new float[SampleRate / 8]);
            Assert.True(detector.LastDetected);
            detector.ProcessMono(new float[SampleRate / 2]);
            Assert.False(detector.LastDetected);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void RmsGateClearsPreviousFeaturesAndIncludesTheThreshold()
    {
        var extractor = new AudioFeatureExtractor(SampleRate);
        var samples = MakeTone(extractor.FftSize);
        var expected = new float[extractor.BandCount];
        float rms = extractor.Extract(samples, expected);
        Assert.Contains(expected, value => value > 0);

        var features = (float[])expected.Clone();
        Assert.Equal(rms, extractor.Extract(samples, features, MathF.BitIncrement(rms)));
        Assert.All(features, value => Assert.Equal(0f, value));
        Assert.Equal(rms, extractor.Extract(samples, features, rms));
        Assert.Equal(expected, features);
    }

    [Fact]
    public void Unload_ClearsFingerprint()
    {
        float[] tone = MakeTone(SampleRate / 2);
        string path = WriteWav(tone);
        try
        {
            var detector = new TargetSoundDetector(SampleRate);
            detector.Load(path);
            Assert.True(detector.IsLoaded);
            detector.Unload();
            Assert.False(detector.IsLoaded);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
