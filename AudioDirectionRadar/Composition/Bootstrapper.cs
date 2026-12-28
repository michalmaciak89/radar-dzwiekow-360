// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Analysis;
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Diagnostics;
using AudioDirectionRadar.Output;
using AudioDirectionRadar.Overlay;
using AudioDirectionRadar.Settings;
using AudioDirectionRadar.Setup;
using AudioDirectionRadar.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AudioDirectionRadar.Composition;

/// <summary>
/// Composition root. Wires every service through
/// <see cref="Microsoft.Extensions.DependencyInjection"/> hosted by
/// <see cref="Microsoft.Extensions.Hosting"/> (specification §3). No service news
/// up its own dependencies — they all flow from here.
/// </summary>
public static class Bootstrapper
{
    public static IHost Build()
    {
        var builder = Host.CreateApplicationBuilder();

        builder.Logging.ClearProviders();
        builder.Logging.AddDebug();
        builder.Logging.SetMinimumLevel(LogLevel.Information);

        var services = builder.Services;

        // Core infrastructure.
        services.AddSingleton<SettingsService>();
        services.AddSingleton<DebugMetrics>();

        // Audio.
        services.AddSingleton<AudioDeviceWatcher>();
        services.AddSingleton<AudioCaptureService>();

        // Setup / virtual device.
        services.AddSingleton<VirtualDeviceService>();

        // Analysis.
        services.AddSingleton<AnalysisEngine>();

        // Output (optional binaural).
        services.AddSingleton<BinauralOutputService>();

        // Overlay.
        services.AddSingleton<RadarRenderer>();
        services.AddSingleton<RadarViewModel>();
        services.AddSingleton<RadarOverlayWindow>();

        // UI.
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
        services.AddTransient<SettingsWindow>();
        services.AddTransient<SetupWizardWindow>();

        return builder.Build();
    }
}
