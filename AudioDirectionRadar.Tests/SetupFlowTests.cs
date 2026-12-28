// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Settings;
using AudioDirectionRadar.Setup;
using Xunit;

namespace AudioDirectionRadar.Tests;

public class SetupFlowTests
{
    private static AudioDeviceInfo Cable(string id = "cable", int count = 8, int mask = 0x63f) =>
        new(id, "CABLE Input", false, 48000, count, 32, "float", mask);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FreshProfileOffersSetupBeforeAnyRouting(bool installed)
    {
        var profile = new AppSettings();
        Assert.Equal(SetupPrompt.Offer, profile.HeadphoneSetup);
        Assert.Equal(SetupStep.Welcome, SetupFlow.FirstStep(profile.HeadphoneSetup, installed));
        Assert.False(profile.AutoSwitchDefaultDevice);
        Assert.False(profile.AutoSwitchMicrophone);
        Assert.Equal(ListeningMode.RadarOnly, profile.ListeningMode);
    }

    [Fact]
    public void RestartRechecksTheDriverAndManualReopeningStartsAtWelcome()
    {
        Assert.Equal(SetupStep.Install, SetupFlow.FirstStep(SetupPrompt.ResumeInstallation, false));
        Assert.Equal(SetupStep.Format, SetupFlow.FirstStep(SetupPrompt.ResumeInstallation, true));
        Assert.Equal(SetupStep.Welcome, SetupFlow.FirstStep(SetupPrompt.Hidden, true));
        Assert.Equal(SetupStep.Format, SetupFlow.DriverStep(true));
        Assert.Equal(SetupStep.Install, SetupFlow.DriverStep(false));
    }

    [Theory]
    [InlineData(2, 0x3, false)]
    [InlineData(6, 0x3f, false)]
    [InlineData(8, 0xff, false)]
    [InlineData(8, 0x67b, false)] // brak centralnego
    [InlineData(8, 0x677, false)] // brak LFE
    [InlineData(8, 0x63f, true)]
    public void FormatStepRequiresTheStandardSpeakerLayout(int count, int mask, bool expected)
    {
        var device = Cable(count: count, mask: mask);
        Assert.Equal(expected, SetupFlow.IsSurround(device));
        Assert.Equal(expected, SetupFlow.CanContinue(SetupStep.Format, SetupFlow.IsSurround(device), false, false, false));
    }

    [Fact]
    public void SourceMustMatchTheSelectedCableAndItsCurrentFormat()
    {
        Assert.False(SetupFlow.IsConnected(null, null));
        Assert.False(SetupFlow.IsConnected(Cable(), null));
        Assert.False(SetupFlow.IsConnected(Cable(), Cable("other")));
        Assert.False(SetupFlow.IsConnected(Cable(), Cable(count: 2, mask: 3)));
        Assert.False(SetupFlow.IsConnected(Cable(count: 2, mask: 3), Cable()));
        Assert.True(SetupFlow.IsConnected(Cable(), Cable("CABLE")));
    }

    [Fact]
    public void LosingTheCableBlocksProgressUntilReconnected()
    {
        foreach (var step in new[] { SetupStep.Route, SetupStep.Headphones, SetupStep.Test })
        {
            Assert.False(SetupFlow.CanContinue(step, true, false, false, false));
            Assert.True(SetupFlow.CanContinue(step, true, true, false, false));
        }
    }

    [Fact]
    public void DirectTestNeedsNoCableButFinishWaitsForMeasurement()
    {
        Assert.True(SetupFlow.CanContinue(SetupStep.Test, false, false, true, false));
        Assert.False(SetupFlow.CanContinue(SetupStep.Test, true, true, false, true));
        Assert.False(SetupFlow.CanContinue(SetupStep.Test, false, false, true, true));
    }
}
