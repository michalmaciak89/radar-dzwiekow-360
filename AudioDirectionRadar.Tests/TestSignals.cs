// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;

namespace AudioDirectionRadar.Tests;

/// <summary>Helpers to synthesise audio frames and signals for the analysis tests.</summary>
internal static class TestSignals
{
    public static AudioFrame MakeFrame(int channels, int mask, int sampleRate, int frameCount)
    {
        var layout = ChannelMapper.BuildLayout(channels, mask);
        var frame = new AudioFrame(channels, frameCount, sampleRate, layout);
        frame.SetFrameCount(frameCount);
        return frame;
    }

    /// <summary>Fills a channel with a sine wave starting at a given phase offset.</summary>
    public static void FillSine(AudioFrame frame, int channel, double freqHz, double amplitude, double phaseSamples = 0)
    {
        int n = frame.FrameCount;
        var buf = frame.Channel(channel);
        double w = 2.0 * Math.PI * freqHz / frame.SampleRate;
        for (int i = 0; i < n; i++)
            buf[i] = (float)(amplitude * Math.Sin(w * (i + phaseSamples)));
    }

    public static void Copy(AudioFrame frame, int from, int to)
    {
        var src = frame.Channel(from);
        var dst = frame.Channel(to);
        Array.Copy(src, dst, frame.FrameCount);
    }

    public static void Silence(AudioFrame frame, int channel) =>
        Array.Clear(frame.Channel(channel), 0, frame.FrameCount);
}
