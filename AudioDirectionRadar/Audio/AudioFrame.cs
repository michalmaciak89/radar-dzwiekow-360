// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
namespace AudioDirectionRadar.Audio;

/// <summary>
/// A reusable, pre-allocated container for one block of de-interleaved audio.
/// Lives on the capture thread and is rewritten in place every callback — it is
/// deliberately mutable and <b>not</b> handed to the UI thread, so the audio
/// callback never allocates. Analyzers read it synchronously on the capture
/// thread and publish small immutable results. See specification §5.
/// </summary>
public sealed class AudioFrame
{
    private float[][] _channels;

    /// <summary>Maximum samples-per-channel the buffers can hold.</summary>
    public int Capacity { get; private set; }

    /// <summary>Number of channels in this frame.</summary>
    public int ChannelCount { get; private set; }

    /// <summary>Valid samples per channel for the current block.</summary>
    public int FrameCount { get; private set; }

    /// <summary>Sample rate of the stream in Hz.</summary>
    public int SampleRate { get; private set; }

    /// <summary>The channel→position layout for this stream.</summary>
    public ChannelLayout Layout { get; private set; }

    public AudioFrame(int channelCount, int capacity, int sampleRate, ChannelLayout layout)
    {
        ChannelCount = channelCount;
        Capacity = capacity;
        SampleRate = sampleRate;
        Layout = layout;
        _channels = new float[channelCount][];
        for (int c = 0; c < channelCount; c++)
            _channels[c] = new float[capacity];
    }

    /// <summary>De-interleaved samples for <paramref name="channel"/>.</summary>
    public float[] this[int channel] => _channels[channel];

    /// <summary>De-interleaved samples for a channel index.</summary>
    public float[] Channel(int channel) => _channels[channel];

    /// <summary>
    /// Ensures the buffers can hold <paramref name="requiredCapacity"/> samples
    /// per channel for the given channel count; reallocates only when they grow.
    /// Called outside the hot path (on format change), never per-callback once
    /// the format is stable.
    /// </summary>
    public void EnsureCapacity(int channelCount, int requiredCapacity, int sampleRate, ChannelLayout layout)
    {
        SampleRate = sampleRate;
        Layout = layout;

        if (channelCount != ChannelCount || _channels.Length != channelCount)
        {
            _channels = new float[channelCount][];
            for (int c = 0; c < channelCount; c++)
                _channels[c] = new float[Math.Max(requiredCapacity, 1)];
            ChannelCount = channelCount;
            Capacity = Math.Max(requiredCapacity, 1);
            return;
        }

        if (requiredCapacity > Capacity)
        {
            for (int c = 0; c < channelCount; c++)
                _channels[c] = new float[requiredCapacity];
            Capacity = requiredCapacity;
        }
    }

    /// <summary>Sets the number of valid samples per channel for this block.</summary>
    public void SetFrameCount(int frameCount) => FrameCount = frameCount;
}
