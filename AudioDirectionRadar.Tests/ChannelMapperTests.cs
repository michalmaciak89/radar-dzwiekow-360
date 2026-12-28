// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;
using Xunit;

namespace AudioDirectionRadar.Tests;

public class ChannelMapperTests
{
    private const int Stereo = (int)(SpeakerPosition.FrontLeft | SpeakerPosition.FrontRight);

    private const int Mask51 = (int)(SpeakerPosition.FrontLeft | SpeakerPosition.FrontRight |
                                     SpeakerPosition.FrontCenter | SpeakerPosition.LowFrequency |
                                     SpeakerPosition.BackLeft | SpeakerPosition.BackRight);

    private const int Mask71 = (int)(SpeakerPosition.FrontLeft | SpeakerPosition.FrontRight |
                                     SpeakerPosition.FrontCenter | SpeakerPosition.LowFrequency |
                                     SpeakerPosition.BackLeft | SpeakerPosition.BackRight |
                                     SpeakerPosition.SideLeft | SpeakerPosition.SideRight);

    [Fact]
    public void Stereo_MapsFrontLeftRight()
    {
        var layout = ChannelMapper.BuildLayout(2, Stereo);
        Assert.Equal(0, layout.IndexOf(SpeakerPosition.FrontLeft));
        Assert.Equal(1, layout.IndexOf(SpeakerPosition.FrontRight));
        Assert.Equal(InputTopology.Stereo, ChannelMapper.ClassifyTopology(layout));
    }

    [Fact]
    public void FiveOne_MapsByAscendingBitOrder()
    {
        var layout = ChannelMapper.BuildLayout(6, Mask51);
        Assert.Equal(0, layout.IndexOf(SpeakerPosition.FrontLeft));
        Assert.Equal(1, layout.IndexOf(SpeakerPosition.FrontRight));
        Assert.Equal(2, layout.IndexOf(SpeakerPosition.FrontCenter));
        Assert.Equal(3, layout.IndexOf(SpeakerPosition.LowFrequency));
        Assert.Equal(4, layout.IndexOf(SpeakerPosition.BackLeft));
        Assert.Equal(5, layout.IndexOf(SpeakerPosition.BackRight));
        Assert.Equal(InputTopology.RealSurround51, ChannelMapper.ClassifyTopology(layout));
    }

    [Fact]
    public void SevenOne_MapsAllEightPositions()
    {
        var layout = ChannelMapper.BuildLayout(8, Mask71);
        Assert.Equal(0, layout.IndexOf(SpeakerPosition.FrontLeft));
        Assert.Equal(1, layout.IndexOf(SpeakerPosition.FrontRight));
        Assert.Equal(2, layout.IndexOf(SpeakerPosition.FrontCenter));
        Assert.Equal(3, layout.IndexOf(SpeakerPosition.LowFrequency));
        Assert.Equal(4, layout.IndexOf(SpeakerPosition.BackLeft));
        Assert.Equal(5, layout.IndexOf(SpeakerPosition.BackRight));
        // SideLeft (0x200) and SideRight (0x400) are the highest bits → last indices.
        Assert.Equal(6, layout.IndexOf(SpeakerPosition.SideLeft));
        Assert.Equal(7, layout.IndexOf(SpeakerPosition.SideRight));
        Assert.Equal(InputTopology.RealSurround71, ChannelMapper.ClassifyTopology(layout));
    }

    [Fact]
    public void IndexToPosition_IsConsistentWithPositionToIndex()
    {
        var layout = ChannelMapper.BuildLayout(8, Mask71);
        for (int i = 0; i < layout.ChannelCount; i++)
        {
            var pos = layout.IndexToPosition[i];
            Assert.Equal(i, layout.IndexOf(pos));
        }
    }

    [Fact]
    public void NoMask_FallsBackToChannelCountDefaults()
    {
        // A 6-channel stream with no mask should still map as 5.1.
        var layout = ChannelMapper.BuildLayout(6, ChannelMapper.DefaultMaskForChannelCount(6));
        Assert.True(layout.Has(SpeakerPosition.BackLeft));
        Assert.True(layout.Has(SpeakerPosition.FrontCenter));
    }

    [Fact]
    public void MaskWithMoreBitsThanChannels_IsClamped()
    {
        // 7.1 mask but only 2 channels reported: only the first two bits get indices.
        var layout = ChannelMapper.BuildLayout(2, Mask71);
        Assert.Equal(0, layout.IndexOf(SpeakerPosition.FrontLeft));
        Assert.Equal(1, layout.IndexOf(SpeakerPosition.FrontRight));
        Assert.False(layout.Has(SpeakerPosition.SideLeft));
    }
}
