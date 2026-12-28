// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.Windows;
using System.Windows.Threading;
using AudioDirectionRadar.Composition;
using AudioDirectionRadar.Settings;
using AudioDirectionRadar.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AudioDirectionRadar;

/// <summary>
/// Application entry point. Builds the DI host, loads settings, and shows the
/// main control window. The overlay and capture are started from there.
/// </summary>
public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        var culture = System.Globalization.CultureInfo.GetCultureInfo("pl-PL");
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;
        base.OnStartup(e);

        _host = Bootstrapper.Build();
        await _host.StartAsync();

        // Load persisted settings before any view model reads them.
        var settings = _host.Services.GetRequiredService<SettingsService>();
        settings.Load();

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var main = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = main;
        main.Show();
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var logger = _host?.Services.GetService<ILogger<App>>();
        logger?.LogError(e.Exception, "Nieobsłużony wyjątek interfejsu.");
        try
        {
            string dir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AudioDirectionRadar");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.AppendAllText(System.IO.Path.Combine(dir, "crash.log"),
                $"{DateTime.Now:o}\n{e.Exception}\n\n");
        }
        catch { /* best effort */ }
        MessageBox.Show(
            "Wystąpił nieoczekiwany błąd. Szczegóły zapisano w dzienniku aplikacji.",
            "Radar Dźwięków 360",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            // Restore the real default output if we auto-switched to VB-CABLE.
            _host.Services.GetService<UI.MainViewModel>()?.RestoreDefaultDevice();

            // Stop capture/output cleanly before the process exits.
            var capture = _host.Services.GetService<Audio.AudioCaptureService>();
            if (capture is not null)
                await capture.DisposeAsync();

            await _host.StopAsync();
            _host.Dispose();
        }
        base.OnExit(e);
    }
}
