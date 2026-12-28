// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using NAudio.Wave;

namespace AudioDirectionRadar.Audio;

/// <summary>
/// Builds a <see cref="ChannelLayout"/> from a capture <see cref="WaveFormat"/>
/// by reading the WAVEFORMATEXTENSIBLE <c>dwChannelMask</c> — never by assuming
/// a fixed channel order. The channel index of a position is the ordinal of the
/// corresponding set bit in the mask, counted from the least-significant bit.
/// This is what makes 5.1-vs-7.1 and per-driver channel orderings work. See
/// specification §6.
/// </summary>
public static class ChannelMapper
{
    /// <summary>Nazwa kierunku do diagnostyki i wyników testu.</summary>
    public static string Label(SpeakerPosition position, int index) => position switch
    {
        SpeakerPosition.FrontLeft => "przód lewy",
        SpeakerPosition.FrontRight => "przód prawy",
        SpeakerPosition.FrontCenter => "środek",
        SpeakerPosition.BackCenter => "tył",
        SpeakerPosition.BackLeft => "tył lewy",
        SpeakerPosition.BackRight => "tył prawy",
        SpeakerPosition.SideLeft => "bok lewy",
        SpeakerPosition.SideRight => "bok prawy",
        SpeakerPosition.FrontLeftOfCenter => "środek lewy",
        SpeakerPosition.FrontRightOfCenter => "środek prawy",
        SpeakerPosition.LowFrequency => "bas (LFE)",
        _ => $"kanał {index + 1}"
    };

    // The order in which mask bits, once set, are assigned channel indices.
    // WAVEFORMATEXTENSIBLE guarantees samples are interleaved in ascending
    // bit-significance order, so we iterate the canonical positions low→high.
    private static readonly SpeakerPosition[] CanonicalBitOrder =
    {
        SpeakerPosition.FrontLeft,          // 0x1
        SpeakerPosition.FrontRight,         // 0x2
        SpeakerPosition.FrontCenter,        // 0x4
        SpeakerPosition.LowFrequency,       // 0x8
        SpeakerPosition.BackLeft,           // 0x10
        SpeakerPosition.BackRight,          // 0x20
        SpeakerPosition.FrontLeftOfCenter,  // 0x40
        SpeakerPosition.FrontRightOfCenter, // 0x80
        SpeakerPosition.BackCenter,         // 0x100
        SpeakerPosition.SideLeft,           // 0x200
        SpeakerPosition.SideRight,          // 0x400
        SpeakerPosition.TopCenter,          // 0x800
        SpeakerPosition.TopFrontLeft,       // 0x1000
        SpeakerPosition.TopFrontCenter,     // 0x2000
        SpeakerPosition.TopFrontRight,      // 0x4000
        SpeakerPosition.TopBackLeft,        // 0x8000
        SpeakerPosition.TopBackCenter,      // 0x10000
        SpeakerPosition.TopBackRight        // 0x20000
    };

    /// <summary>
    /// Builds a layout from a wave format. If the format carries a channel mask
    /// it is used directly; otherwise a sensible default mask is synthesised
    /// from the channel count (e.g. stereo → FL|FR).
    /// </summary>
    public static ChannelLayout BuildLayout(WaveFormat format)
    {
        ArgumentNullException.ThrowIfNull(format);

        int mask = ExtractChannelMask(format);
        if (mask == 0)
            mask = DefaultMaskForChannelCount(format.Channels);

        return BuildLayout(format.Channels, mask);
    }

    /// <summary>
    /// Builds a layout directly from a channel count and mask. Exposed primarily
    /// for unit testing the mask→index mapping against known layouts.
    /// </summary>
    public static ChannelLayout BuildLayout(int channelCount, int channelMask)
    {
        if (channelCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(channelCount));

        var positionToIndex = new Dictionary<SpeakerPosition, int>();
        var indexToPosition = new SpeakerPosition[channelCount];
        for (int i = 0; i < channelCount; i++)
            indexToPosition[i] = SpeakerPosition.None;

        // Assign channel indices in ascending bit order. We only assign up to
        // channelCount channels — a mask claiming more positions than the stream
        // actually carries is clamped rather than trusted.
        int nextIndex = 0;
        foreach (var position in CanonicalBitOrder)
        {
            if (nextIndex >= channelCount)
                break;
            if ((channelMask & (int)position) != 0)
            {
                positionToIndex[position] = nextIndex;
                indexToPosition[nextIndex] = position;
                nextIndex++;
            }
        }

        // Any remaining bits beyond the channel count, or any channels left over
        // when the mask sets fewer bits than there are channels, simply stay
        // unmapped (SpeakerPosition.None) — the analyzers ignore those.
        return new ChannelLayout(channelCount, channelMask, positionToIndex, indexToPosition);
    }

    /// <summary>
    /// Pulls <c>dwChannelMask</c> out of a <see cref="WaveFormat"/>. NAudio does
    /// not expose the mask as a public property, so we serialise the format to
    /// the standard WAVEFORMATEXTENSIBLE byte layout and read the field at its
    /// fixed offset. Returns 0 when the format is not extensible (e.g. a plain
    /// stereo IEEE-float format that carries no mask).
    /// </summary>
    private static int ExtractChannelMask(WaveFormat format)
    {
        if (format is not WaveFormatExtensible)
            return 0;

        // WaveFormat.Serialize writes:
        //   int  totalSize            [0..4)
        //   short formatTag           [4..6)
        //   short channels            [6..8)
        //   int  sampleRate           [8..12)
        //   int  avgBytesPerSec       [12..16)
        //   short blockAlign          [16..18)
        //   short bitsPerSample       [18..20)
        //   short cbSize              [20..22)
        // WaveFormatExtensible.Serialize then appends:
        //   short wValidBitsPerSample [22..24)
        //   int  dwChannelMask        [24..28)
        //   guid subFormat            [28..44)
        using var ms = new MemoryStream(44);
        using var bw = new BinaryWriter(ms);
        format.Serialize(bw);
        bw.Flush();
        var bytes = ms.ToArray();
        if (bytes.Length < 28)
            return 0;
        return BitConverter.ToInt32(bytes, 24);
    }

    /// <summary>
    /// Synthesises a conventional channel mask from a bare channel count, used
    /// when the format has no explicit mask. These are the layouts Windows uses
    /// by default for the common channel counts.
    /// </summary>
    public static int DefaultMaskForChannelCount(int channels) => channels switch
    {
        1 => (int)SpeakerPosition.FrontCenter,
        2 => (int)(SpeakerPosition.FrontLeft | SpeakerPosition.FrontRight),
        3 => (int)(SpeakerPosition.FrontLeft | SpeakerPosition.FrontRight |
                   SpeakerPosition.LowFrequency),
        4 => (int)(SpeakerPosition.FrontLeft | SpeakerPosition.FrontRight |
                   SpeakerPosition.BackLeft | SpeakerPosition.BackRight),
        6 => (int)(SpeakerPosition.FrontLeft | SpeakerPosition.FrontRight |
                   SpeakerPosition.FrontCenter | SpeakerPosition.LowFrequency |
                   SpeakerPosition.BackLeft | SpeakerPosition.BackRight),
        8 => (int)(SpeakerPosition.FrontLeft | SpeakerPosition.FrontRight |
                   SpeakerPosition.FrontCenter | SpeakerPosition.LowFrequency |
                   SpeakerPosition.BackLeft | SpeakerPosition.BackRight |
                   SpeakerPosition.SideLeft | SpeakerPosition.SideRight),
        _ => 0
    };

    /// <summary>
    /// Classifies a layout into an <see cref="InputTopology"/> based on the
    /// independent surround channels actually present. Whether a 7.1-capable
    /// endpoint is real or virtual cannot be told from the layout alone — that
    /// is resolved by the caller using the device id (VB-CABLE detection).
    /// </summary>
    public static InputTopology ClassifyTopology(ChannelLayout layout)
    {
        bool hasRear = layout.Has(SpeakerPosition.BackLeft) && layout.Has(SpeakerPosition.BackRight);
        bool hasSide = layout.Has(SpeakerPosition.SideLeft) && layout.Has(SpeakerPosition.SideRight);
        bool hasFront = layout.Has(SpeakerPosition.FrontLeft) && layout.Has(SpeakerPosition.FrontRight);

        if (hasFront && hasRear && hasSide && layout.ChannelCount >= 8)
            return InputTopology.RealSurround71;
        if (hasFront && (hasRear || hasSide) && layout.ChannelCount >= 6)
            return InputTopology.RealSurround51;
        if (layout.ChannelCount == 2)
            return InputTopology.Stereo;
        return InputTopology.Generic;
    }
}
