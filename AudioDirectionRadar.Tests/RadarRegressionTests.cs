// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using AudioDirectionRadar.Analysis;
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Diagnostics;
using AudioDirectionRadar.Output;
using AudioDirectionRadar.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using NAudio.Wave;
using Xunit;

namespace AudioDirectionRadar.Tests;

public sealed class RadarRegressionTests
{
    private const int Rate = 48000;
    private static AudioFrame Frame(int count, int channel, int mask = 0)
    {
        var frame = TestSignals.MakeFrame(count, mask == 0 ? ChannelMapper.DefaultMaskForChannelCount(count) : mask, Rate, 6000);
        if (channel >= 0)
            TestSignals.FillSine(frame, channel, 500, .1);
        return frame;
    }

    private static async Task<AnalysisEngine> WithTarget()
    {
        var engine = new AnalysisEngine(NullLogger<AnalysisEngine>.Instance, null, new DebugMetrics());
        string path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.wav");
        try
        {
            var frame = Frame(2, 0);
            using (var wav = new WaveFileWriter(path, WaveFormat.CreateIeeeFloatWaveFormat(Rate, 1)))
                wav.WriteSamples(frame[0], 0, frame.FrameCount);
            await engine.LoadTargetAsync(path);
            Assert.True(engine.IsTargetLoaded);
            engine.SetTargetEnabled(true);
            return engine;
        }
        finally { File.Delete(path); }
    }

    [Theory]
    [InlineData(0, 270, true)]
    [InlineData(1, 90, true)]
    [InlineData(0, 270, false)]
    [InlineData(1, 90, false)]
    public async Task StereoTargetAndSectorAgree(int channel, double angle, bool interpolate)
    {
        using var e = await WithTarget();
        e.UpdateParameters(AnalysisParameters.Default with { InterpolateDirection = interpolate });
        e.ProcessFrame(Frame(2, channel));
        var snap = e.CurrentSnapshot!;
        Assert.Equal(angle, Assert.Single(snap.Directions.ToArray()).AngleDegrees);
        Assert.Equal(angle, Assert.Single(snap.Targets.ToArray()).AngleDegrees);
    }

    [Fact]
    public async Task SameChannelCountDifferentMaskRebuildsTargetDirections()
    {
        using var e = await WithTarget();
        e.ProcessFrame(Frame(6, 4, 0x3f));
        Assert.Equal(225, e.CurrentSnapshot!.TargetAngleDegrees);
        e.ProcessFrame(Frame(6, 4, 0x60f));
        Assert.Equal(270, e.CurrentSnapshot!.TargetAngleDegrees);
        e.ProcessFrame(Frame(6, -1, 0x3f));
        Assert.False(e.CurrentSnapshot!.TargetDetected);
    }

    [Fact]
    public async Task DetectionDoesNotReviveHeldHitAfterDisable()
    {
        using var e = await WithTarget();
        e.ProcessFrame(Frame(2, 0));
        Assert.True(e.CurrentSnapshot!.TargetDetected);
        e.SetTargetEnabled(false);
        Assert.False(e.CurrentSnapshot!.TargetDetected);
        e.SetTargetEnabled(true);
        e.ProcessFrame(Frame(2, -1));
        Assert.False(e.CurrentSnapshot!.TargetDetected);
    }

    [Fact]
    public async Task StopClearsSessionAndSnapshotsAreIndependentOfLaterWrites()
    {
        using var e = await WithTarget();
        e.ProcessFrame(Frame(2, 0));
        var old = e.CurrentSnapshot!;
        e.ProcessFrame(Frame(8, 1));
        e.ProcessFrame(Frame(8, 1));
        Assert.Equal(2, old.ChannelCount);
        Assert.Equal(270, old.TargetAngleDegrees);
        e.ResetSession();
        Assert.Null(e.CurrentSnapshot);
        Assert.Equal("—", e.CurrentModeName);
        e.ProcessFrame(Frame(8, -1));
        Assert.False(e.CurrentSnapshot!.TargetDetected);
        Assert.Equal(0, e.CurrentSnapshot!.DirectionCount);
    }

    [Fact]
    public void ReferenceMp3MatchesItselfAndRejectsTwoKilohertz()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sweep.mp3");
        using var detector = new TargetSoundDetector(Rate);
        detector.Load(path);
        detector.ProcessMono(TargetSoundDetector.ReadMonoResampled(path, Rate));
        Assert.True(detector.LastDetected);
        detector.Reset();
        var input = TestSignals.MakeFrame(1, 4, Rate, Rate);
        TestSignals.FillSine(input, 0, 2000, .1);
        for (int i = 0; i < Rate; i += 480)
        {
            detector.ProcessMono(input[0].AsSpan(i, 480));
            Assert.False(detector.LastDetected);
        }
    }

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(7)]
    public void ARearOrSideChannelDoesNotProveSurround(int index)
    {
        var frame = Frame(8, index);
        var detector = new DownmixDetector(frame.Layout, Rate);
        for (int i = 0; i < 13; i++) detector.Accumulate(frame);
        var result = detector.Evaluate(new AudioDeviceInfo("a", "Test", true, Rate, 8, 32, "", 0x63f), false);
        Assert.False(result.ChannelsIndependent);
        Assert.Equal(CapabilityConfidence.Low, result.Confidence);
        Assert.Contains("przód lewy", result.Recommendation);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SurroundChecksAllDirectionalPairsAndExcludesLfe(bool copyRear)
    {
        var f = Frame(8, -1);
        for (int i = 0; i < 8; i++)
            if (i != 3) TestSignals.FillSine(f, i, 400 + i * 80, .1);
        if (copyRear) TestSignals.Copy(f, 4, 6);
        var test = new DownmixDetector(f.Layout, Rate);
        for (int i = 0; i < 12; i++) test.Accumulate(f);
        var result = test.Evaluate(new AudioDeviceInfo("a", "Test", true, Rate, 8, 32, "", 0x63f), true);
        Assert.Equal(!copyRear, result.ChannelsIndependent);
        Assert.Equal(!copyRear, result.Confidence == CapabilityConfidence.High);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(2, 2)]
    [InlineData(4, 5)]
    [InlineData(6, 7)]
    public void BinauralImpulseIsMirrorSymmetric(int first, int mirror)
    {
        static float[] Output(int channel)
        {
            var frame = Frame(8, -1);
            frame[channel][0] = .5f;
            var samples = new float[frame.FrameCount * 2];
            new BinauralRenderer(frame.Layout, Rate).Render(frame, samples);
            return samples;
        }
        var a = Output(first);
        var b = Output(mirror);
        Assert.True(a.Max() > 0);
        for (int i = 0; i < a.Length; i++)
            Assert.Equal(a[i], b[i ^ 1], 6);
    }

    [Fact]
    public void RearCenterHasNoTimeDifferenceOrShadow()
    {
        var cue = new HrtfDataset(Rate).GetCue(180);
        Assert.Equal(new HrtfCue(0, 0, 1, 1, false, false), cue);
    }

    [Fact]
    public void InvalidBandGetsSameLimitsAsDsp()
    {
        var settings = new AppSettings { BandLowHz = 1000, BandHighHz = 800 };
        settings.Normalize();
        var filter = new BandPassFilter(2, Rate, settings.BandLowHz, settings.BandHighHz);
        Assert.Equal(1050, settings.BandHighHz);
        Assert.Equal(settings.BandHighHz, filter.HighHz);
    }
}
