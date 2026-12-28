// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using NAudio.CoreAudioApi;

namespace AudioDirectionRadar.Audio;

/// <summary>
/// An immutable snapshot of the facts about an audio render endpoint that the
/// UI and analysis layers care about. Decoupled from NAudio's <see cref="MMDevice"/>
/// so the rest of the app does not hold COM objects. See specification §6.
/// </summary>
public sealed class AudioDeviceInfo
{
    public string Id { get; }
    public string FriendlyName { get; }
    public bool IsDefault { get; }
    public int SampleRate { get; }
    public int ChannelCount { get; }
    public int BitsPerSample { get; }
    public string SampleFormat { get; }
    public int ChannelMask { get; }

    public AudioDeviceInfo(
        string id,
        string friendlyName,
        bool isDefault,
        int sampleRate,
        int channelCount,
        int bitsPerSample,
        string sampleFormat,
        int channelMask)
    {
        Id = id;
        FriendlyName = friendlyName;
        IsDefault = isDefault;
        SampleRate = sampleRate;
        ChannelCount = channelCount;
        BitsPerSample = bitsPerSample;
        SampleFormat = sampleFormat;
        ChannelMask = channelMask;
    }

    public string DisplayName => ChannelCount > 0
        ? $"{FriendlyName} · {ChannelCount} kan. · {SampleRate / 1000d:0.##} kHz"
        : FriendlyName;

    public override string ToString() => DisplayName;
}
