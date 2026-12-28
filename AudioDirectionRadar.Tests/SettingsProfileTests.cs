// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using AudioDirectionRadar.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AudioDirectionRadar.Tests;

public sealed class SettingsProfileTests : IDisposable
{
    private readonly string _profile = Path.Combine(Path.GetTempPath(), $"radar-{Guid.NewGuid():N}.json");
    private SettingsService Open() => new(NullLogger<SettingsService>.Instance, _profile);

    [Fact]
    public void SetupSurvivesInstallationRestartSkipAndSubsequentSettingsEdits()
    {
        var first = Open();
        first.Load();
        Assert.Equal(SetupPrompt.Offer, first.Current.HeadphoneSetup);
        first.Current.HeadphoneSetup = SetupPrompt.ResumeInstallation;
        Assert.True(first.Save());

        var resume = Open();
        resume.Load();
        Assert.Equal(SetupPrompt.ResumeInstallation, resume.Current.HeadphoneSetup);
        resume.Current.HeadphoneSetup = SetupPrompt.Hidden;
        Assert.True(resume.Save());
        var draft = resume.Current.Clone();
        draft.RadarSize = 400;
        Assert.True(resume.Commit(draft));

        var next = Open();
        next.Load();
        Assert.Equal(SetupPrompt.Hidden, next.Current.HeadphoneSetup);
        Assert.Equal(400, next.Current.RadarSize);
        Assert.False(next.Current.AutoSwitchDefaultDevice);
        Assert.False(next.Current.AutoSwitchMicrophone);
    }

    [Fact]
    public void DiscardedDraftDoesNotAffectNextSave()
    {
        var settings = Open();
        var draft = settings.Current.Clone();
        draft.RadarSize = 515;
        draft.AutoSwitchDefaultDevice = true;
        draft.AutoSwitchMicrophone = true;
        settings.Current.TargetHoldSeconds = 3.2;
        Assert.True(settings.Save());
        var reopened = Open();
        reopened.Load();
        Assert.Equal(320, reopened.Current.RadarSize);
        Assert.Equal(3.2, reopened.Current.TargetHoldSeconds);
        Assert.False(reopened.Current.AutoSwitchDefaultDevice);
        Assert.False(reopened.Current.AutoSwitchMicrophone);
    }

    [Fact]
    public void LegacyProfileKeepsChoicesWithoutEnablingMicrophoneOrRoleOverrides()
    {
        File.WriteAllText(_profile, """
            {"AutoSwitchDefaultDevice":true,"RestoreDefaultDeviceId":"out","RestoreRecordingDeviceId":"mic",
             "BandLowHz":1000,"BandHighHz":800,"TargetOnlyMode":true,"TargetEnabled":true}
            """);
        var settings = Open();
        settings.Load();
        Assert.True(settings.Current.AutoSwitchDefaultDevice);
        Assert.False(settings.Current.AutoSwitchMicrophone);
        Assert.False(settings.Current.OverridePlaybackRestore);
        Assert.False(settings.Current.OverrideRecordingRestore);
        Assert.Equal("mic", settings.Current.RestoreRecordingDeviceId);
        Assert.Equal("out", settings.Current.RestoreDefaultDeviceId);
        Assert.Equal(1050, settings.Current.BandHighHz);
        Assert.False(settings.Current.TargetEnabled);
        Assert.False(settings.Current.TargetOnlyMode);
    }

    [Fact]
    public void ResetPublishesTheSameDefaultsAsThePersistedProfile()
    {
        var settings = Open();
        Assert.True(settings.Commit(new AppSettings {
            TargetPath = "sample.wav", TargetEnabled = true, TargetThreshold = .85f,
            TargetOnlyMode = true, ListeningMode = ListeningMode.Binaural
        }));
        AppSettings? observed = null;
        settings.Changed += (_, values) => observed = values;
        settings.Reset();
        var reopened = Open();
        reopened.Load();
        Assert.Same(settings.Current, observed);
        Assert.False(observed!.TargetEnabled);
        Assert.Null(observed.TargetPath);
        Assert.Equal(.62f, observed.TargetThreshold);
        Assert.Equal(ListeningMode.RadarOnly, reopened.Current.ListeningMode);
        Assert.Equal(reopened.Current.TargetThreshold, observed.TargetThreshold);
    }

    public void Dispose()
    {
        File.Delete(_profile);
        File.Delete(_profile + ".tmp");
    }
}
