// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
namespace AudioDirectionRadar.Audio;

/// <summary>
/// Well-known speaker positions, matching the WAVEFORMATEXTENSIBLE
/// <c>dwChannelMask</c> bit definitions. These are the canonical positions we
/// map physical capture channels onto; the radar then maps positions to
/// directions. See specification §6.
/// </summary>
[Flags]
public enum SpeakerPosition
{
    None = 0x0,
    FrontLeft = 0x1,
    FrontRight = 0x2,
    FrontCenter = 0x4,
    LowFrequency = 0x8,
    BackLeft = 0x10,
    BackRight = 0x20,
    FrontLeftOfCenter = 0x40,
    FrontRightOfCenter = 0x80,
    BackCenter = 0x100,
    SideLeft = 0x200,
    SideRight = 0x400,
    TopCenter = 0x800,
    TopFrontLeft = 0x1000,
    TopFrontCenter = 0x2000,
    TopFrontRight = 0x4000,
    TopBackLeft = 0x8000,
    TopBackCenter = 0x10000,
    TopBackRight = 0x20000
}

/// <summary>
/// An immutable description of how the channels of a captured stream map onto
/// speaker positions. Built by <see cref="ChannelMapper"/> from the channel
/// mask (never from a fixed channel order), so different driver channel
/// orderings and 5.1-vs-7.1 layouts are handled correctly.
/// </summary>
public sealed class ChannelLayout
{
    /// <summary>Number of channels in the captured stream.</summary>
    public int ChannelCount { get; }

    /// <summary>The raw <c>dwChannelMask</c> the layout was derived from.</summary>
    public int ChannelMask { get; }

    /// <summary>
    /// position → channel index. Only positions present in the stream are keyed.
    /// </summary>
    public IReadOnlyDictionary<SpeakerPosition, int> PositionToIndex { get; }

    /// <summary>
    /// channel index → speaker position, ordered by channel index. Length equals
    /// <see cref="ChannelCount"/>. Channels with no known position map to
    /// <see cref="SpeakerPosition.None"/>.
    /// </summary>
    public IReadOnlyList<SpeakerPosition> IndexToPosition { get; }

    public ChannelLayout(
        int channelCount,
        int channelMask,
        IReadOnlyDictionary<SpeakerPosition, int> positionToIndex,
        IReadOnlyList<SpeakerPosition> indexToPosition)
    {
        ChannelCount = channelCount;
        ChannelMask = channelMask;
        PositionToIndex = positionToIndex;
        IndexToPosition = indexToPosition;
    }

    /// <summary>True if the stream has a discrete channel for the given position.</summary>
    public bool Has(SpeakerPosition position) => PositionToIndex.ContainsKey(position);

    /// <summary>
    /// Returns the channel index for a position, or -1 when the position is not
    /// present in the stream.
    /// </summary>
    public int IndexOf(SpeakerPosition position) =>
        PositionToIndex.TryGetValue(position, out var idx) ? idx : -1;
}
