// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Analysis;
using Xunit;

namespace AudioDirectionRadar.Tests;

public class RmsPeakCalculatorTests
{
    [Fact]
    public void Rms_OfConstant_EqualsConstant()
    {
        var samples = new float[256];
        Array.Fill(samples, 0.5f);
        Assert.Equal(0.5f, RmsPeakCalculator.Rms(samples), 4);
    }

    [Fact]
    public void Rms_OfFullScaleSine_IsAboutHalfRootTwo()
    {
        var samples = new float[48000];
        double w = 2.0 * Math.PI * 1000 / 48000;
        for (int i = 0; i < samples.Length; i++)
            samples[i] = (float)Math.Sin(w * i);
        Assert.Equal(1.0 / Math.Sqrt(2), RmsPeakCalculator.Rms(samples), 2);
    }

    [Fact]
    public void Peak_ReturnsMaxAbsolute()
    {
        var samples = new float[] { 0.1f, -0.9f, 0.4f, 0.2f };
        Assert.Equal(0.9f, RmsPeakCalculator.Peak(samples), 4);
    }

    [Fact]
    public void Compute_MatchesIndividualCalls()
    {
        var samples = new float[] { 0.2f, -0.4f, 0.6f, -0.1f };
        RmsPeakCalculator.Compute(samples, out float rms, out float peak);
        Assert.Equal(RmsPeakCalculator.Rms(samples), rms, 5);
        Assert.Equal(RmsPeakCalculator.Peak(samples), peak, 5);
    }
}

public class SmoothingFilterTests
{
    [Fact]
    public void AttackRisesFasterThanReleaseFalls()
    {
        var fast = new SmoothingFilter(1, attack: 0.8f, release: 0.1f);
        float afterAttack = fast.Process(0, 1.0f);

        var slow = new SmoothingFilter(1, attack: 0.8f, release: 0.1f);
        slow.Process(0, 1.0f);        // ramp up first
        float beforeRelease = slow.Peek(0);
        float afterRelease = slow.Process(0, 0.0f);

        // One attack step covers 80% of the gap; one release step only 10%.
        Assert.Equal(0.8f, afterAttack, 3);
        Assert.Equal(beforeRelease * 0.9f, afterRelease, 3);
    }

    [Fact]
    public void Reset_ClearsState()
    {
        var filter = new SmoothingFilter(1, 0.5f, 0.5f);
        filter.Process(0, 1.0f);
        filter.Reset();
        Assert.Equal(0f, filter.Peek(0));
    }
}

public class BandPassFilterTests
{
    private const int SampleRate = 48000;

    private static float SteadyStateRms(BandPassFilter filter, double freqHz)
    {
        // Run long enough for the filter to settle, measure the tail.
        int n = SampleRate; // 1 second
        var input = new float[n];
        var output = new float[n];
        double w = 2.0 * Math.PI * freqHz / SampleRate;
        for (int i = 0; i < n; i++)
            input[i] = (float)Math.Sin(w * i);

        filter.Reset();
        filter.Process(0, input, output, n);

        double sum = 0;
        int tail = n / 2;
        for (int i = tail; i < n; i++)
            sum += output[i] * (double)output[i];
        return (float)Math.Sqrt(sum / (n - tail));
    }

    [Fact]
    public void PassesMidBand_AttenuatesOutOfBand()
    {
        var filter = new BandPassFilter(1, SampleRate, lowHz: 150, highHz: 2500);

        float mid = SteadyStateRms(filter, 1000);   // inside band
        float low = SteadyStateRms(filter, 30);      // well below band
        float high = SteadyStateRms(filter, 12000);  // well above band

        Assert.True(mid > 0.5f, $"mid-band RMS too low: {mid}");
        Assert.True(low < mid * 0.2f, $"low not attenuated: low={low}, mid={mid}");
        Assert.True(high < mid * 0.2f, $"high not attenuated: high={high}, mid={mid}");
    }

    [Fact]
    public void BlocksDc()
    {
        var filter = new BandPassFilter(1, SampleRate, 150, 2500);
        var input = new float[SampleRate];
        var output = new float[SampleRate];
        Array.Fill(input, 1.0f);
        filter.Process(0, input, output, input.Length);
        // After settling the DC component is removed.
        Assert.True(Math.Abs(output[^1]) < 0.01f, $"DC not blocked: {output[^1]}");
    }
}
