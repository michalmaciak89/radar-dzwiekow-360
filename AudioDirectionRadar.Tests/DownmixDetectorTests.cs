// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Analysis;
using AudioDirectionRadar.Audio;
using Xunit;

namespace AudioDirectionRadar.Tests;

public class DownmixDetectorTests
{
    private const int SampleRate = 48000;
    private const int Mask71 = (int)(SpeakerPosition.FrontLeft | SpeakerPosition.FrontRight |
                                     SpeakerPosition.FrontCenter | SpeakerPosition.LowFrequency |
                                     SpeakerPosition.BackLeft | SpeakerPosition.BackRight |
                                     SpeakerPosition.SideLeft | SpeakerPosition.SideRight);

    private static AudioDeviceInfo FakeDevice(int channels) =>
        new("id", "Test 7.1", true, SampleRate, channels, 32, "IEEE Float", Mask71);

    private static void Run(DownmixDetector detector, Action<AudioFrame> fill, int totalSamples = SampleRate * 2)
    {
        int block = 4800;
        int done = 0;
        var layout = ChannelMapper.BuildLayout(8, Mask71);
        while (done < totalSamples)
        {
            var frame = new AudioFrame(8, block, SampleRate, layout);
            frame.SetFrameCount(block);
            fill(frame);
            detector.Accumulate(frame);
            done += block;
        }
    }

    [Fact]
    public void IndependentSurround_IsHighConfidenceSurround()
    {
        var layout = ChannelMapper.BuildLayout(8, Mask71);
        var detector = new DownmixDetector(layout, SampleRate);

        Run(detector, frame =>
        {
            // Different frequency per channel → low pairwise correlation, real energy everywhere.
            TestSignals.FillSine(frame, 0, 200, 0.4);  // FL
            TestSignals.FillSine(frame, 1, 300, 0.4);  // FR
            TestSignals.FillSine(frame, 2, 330, 0.3);  // FC
            TestSignals.FillSine(frame, 3, 60, 0.3);   // LFE
            TestSignals.FillSine(frame, 4, 440, 0.4);  // BL
            TestSignals.FillSine(frame, 5, 550, 0.4);  // BR
            TestSignals.FillSine(frame, 6, 660, 0.4);  // SL
            TestSignals.FillSine(frame, 7, 770, 0.4);  // SR
        });

        var result = detector.Evaluate(FakeDevice(8), isVirtualDevice: false);

        Assert.True(result.SurroundChannelsActive);
        Assert.True(result.ChannelsIndependent);
        Assert.Equal(CapabilityConfidence.High, result.Confidence);
        Assert.Equal(InputTopology.RealSurround71, result.RecommendedTopology);
    }

    [Fact]
    public void DuplicatedSurround_IsDetectedAsDownmix()
    {
        var layout = ChannelMapper.BuildLayout(8, Mask71);
        var detector = new DownmixDetector(layout, SampleRate);

        Run(detector, frame =>
        {
            TestSignals.FillSine(frame, 0, 200, 0.4);  // FL
            TestSignals.FillSine(frame, 1, 300, 0.4);  // FR
            TestSignals.FillSine(frame, 2, 330, 0.3);  // FC
            TestSignals.Silence(frame, 3);             // LFE
            // Rear/side duplicate the fronts exactly → correlation ≈ 1.
            TestSignals.Copy(frame, 0, 4);             // BL = FL
            TestSignals.Copy(frame, 1, 5);             // BR = FR
            TestSignals.Copy(frame, 0, 6);             // SL = FL
            TestSignals.Copy(frame, 1, 7);             // SR = FR
        });

        var result = detector.Evaluate(FakeDevice(8), isVirtualDevice: false);

        Assert.False(result.ChannelsIndependent);
        Assert.True(result.MaxPairCorrelation > 0.98);
        Assert.Equal(InputTopology.Stereo, result.RecommendedTopology);
    }

    [Fact]
    public void SilentSurround_IsDetectedAsDownmix()
    {
        var layout = ChannelMapper.BuildLayout(8, Mask71);
        var detector = new DownmixDetector(layout, SampleRate);

        Run(detector, frame =>
        {
            TestSignals.FillSine(frame, 0, 200, 0.4);  // FL
            TestSignals.FillSine(frame, 1, 300, 0.4);  // FR
            TestSignals.FillSine(frame, 2, 330, 0.3);  // FC
            TestSignals.Silence(frame, 3);
            TestSignals.Silence(frame, 4);             // BL silent
            TestSignals.Silence(frame, 5);             // BR silent
            TestSignals.Silence(frame, 6);             // SL silent
            TestSignals.Silence(frame, 7);             // SR silent
        });

        var result = detector.Evaluate(FakeDevice(8), isVirtualDevice: false);

        Assert.False(result.SurroundChannelsActive);
        Assert.Equal(InputTopology.Stereo, result.RecommendedTopology);
    }
}
