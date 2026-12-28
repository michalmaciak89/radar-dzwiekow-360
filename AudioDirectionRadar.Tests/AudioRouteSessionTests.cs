// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Settings;
using AudioDirectionRadar.Setup;
using NAudio.CoreAudioApi;
using Xunit;

namespace AudioDirectionRadar.Tests;

public class AudioRouteSessionTests
{
    private static readonly EndpointDefaults Playback = new("A", "B", "C");
    private static readonly EndpointDefaults Mic = new("M1", "M2", "M3");

    [Fact]
    public void LegacyRestoreIdsDoNotOverrideWindowsRolesOrTouchMicrophone()
    {
        var writes = new List<EndpointDefaults>();
        var session = new AudioRouteSession(flow => { Assert.Equal(DataFlow.Render, flow); return Playback; },
            target => { writes.Add(target); return true; });
        session.Start("cable", null, false);
        Assert.True(session.Restore(new AppSettings { RestoreDefaultDeviceId = "A", RestoreRecordingDeviceId = "M2" }));
        Assert.Equal(new[] { EndpointDefaults.All("cable"), Playback }, writes);
        Assert.False(session.Active);
    }

    [Fact]
    public void FailedMicrophoneSwitchRollsBackBothRoles()
    {
        var writes = new List<EndpointDefaults>();
        var session = new AudioRouteSession(flow => flow == DataFlow.Render ? Playback : Mic,
            target => { writes.Add(target); return target.Multimedia != "input"; });
        Assert.Throws<InvalidOperationException>(() => session.Start("output", "input", false));
        Assert.Equal(new[] { EndpointDefaults.All("output"), EndpointDefaults.All("input"), Playback, Mic }, writes);
        Assert.False(session.Active);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void WizardAndRollbackAlwaysPreferOriginalRoles(bool wizard, bool rollback)
    {
        EndpointDefaults? last = null;
        var session = new AudioRouteSession(_ => Playback, value => { last = value; return true; });
        session.Start("cable", null, wizard);
        var settings = new AppSettings { OverridePlaybackRestore = true, RestoreDefaultDeviceId = "Z" };
        Assert.True(session.Restore(settings, rollback));
        Assert.Equal(wizard || rollback ? Playback : EndpointDefaults.All("Z"), last);
    }

    [Fact]
    public void CableSelectionRequiresExplicitChoiceWhenAmbiguous()
    {
        static AudioDeviceInfo Device(string id, string name) => new(id, name, false, 48000, 8, 32, "", 0x63f);
        var voice = Device("not-cable", "Voicemeeter Input (VB-Audio Voicemeeter VAIO)");
        var first = Device("one", "CABLE Input (VB-Audio Virtual Cable)");
        var second = Device("two", "CABLE Input (VB-Audio Virtual Cable)");
        Assert.Null(VirtualDeviceService.SelectCable([voice], null));
        Assert.Same(first, VirtualDeviceService.SelectCable([voice, first], null));
        Assert.Null(VirtualDeviceService.SelectCable([first, second], null));
        Assert.Same(second, VirtualDeviceService.SelectCable([first, second], "two"));
    }
}
