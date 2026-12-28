// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Settings;

namespace AudioDirectionRadar.Setup;

internal enum SetupStep { Welcome, Install, Format, Route, Headphones, Test }

/// <summary>Decyzje kreatora niezależne od okna, sterownika i sprzętu.</summary>
internal static class SetupFlow
{
    internal static SetupStep FirstStep(SetupPrompt prompt, bool installed) =>
        prompt == SetupPrompt.ResumeInstallation ? DriverStep(installed) : SetupStep.Welcome;

    internal static SetupStep DriverStep(bool installed) => installed ? SetupStep.Format : SetupStep.Install;

    // Osiem kanałów może opisywać inny układ, np. z dodatkowymi głośnikami przednimi.
    internal static bool IsSurround(AudioDeviceInfo? device) =>
        device is { ChannelCount: 8 } && device.ChannelMask == ChannelMapper.DefaultMaskForChannelCount(8);

    internal static bool IsConnected(AudioDeviceInfo? cable, AudioDeviceInfo? active) =>
        IsSurround(cable) && IsSurround(active) && string.Equals(cable!.Id, active!.Id, StringComparison.OrdinalIgnoreCase);

    internal static bool CanContinue(SetupStep step, bool ready, bool connected, bool currentSourceOnly, bool testing) =>
        step switch
        {
            SetupStep.Format => ready,
            SetupStep.Route or SetupStep.Headphones => connected,
            SetupStep.Test => !testing && (currentSourceOnly || connected),
            _ => true
        };
}
