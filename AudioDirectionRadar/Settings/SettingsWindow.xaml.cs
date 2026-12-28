// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.Windows;
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Output;
using AudioDirectionRadar.Setup;

namespace AudioDirectionRadar.Settings;

/// <summary>Okno edytuje niezależny szkic. Tylko przycisk Zapisz przekazuje go aplikacji.</summary>
public partial class SettingsWindow : Window
{
    private readonly SettingsService _settings;

    public SettingsWindow(SettingsService settings, BinauralOutputService outputs, VirtualDeviceService devices)
    {
        _settings = settings;
        InitializeComponent();
        RestoreOutput.ItemsSource = Choices(outputs.GetPhysicalOutputDevices(), settings.Current.RestoreDefaultDeviceId);
        RestoreInput.ItemsSource = Choices(devices.GetPhysicalCaptureDevices(), settings.Current.RestoreRecordingDeviceId);
        DataContext = settings.Current.Clone();
    }

    private static IReadOnlyList<AudioDeviceInfo> Choices(IReadOnlyList<AudioDeviceInfo> items, string? saved)
    {
        if (saved == null || items.Any(d => d.Id == saved))
            return items;
        return [..items, new AudioDeviceInfo(saved, "Urządzenie niedostępne", false, 0, 0, 0, "", 0)];
    }

    private void OnBandChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (BandHighHzSlider != null)
            BandHighHzSlider.Minimum = Math.Max(800, e.NewValue + 50);
    }

    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        var draft = (AppSettings)DataContext;
        draft.BandHighHz = (int)BandHighHzSlider.Value;
        if (draft.AutoSwitchDefaultDevice &&
            ((draft.OverridePlaybackRestore && RestoreOutput.SelectedItem is not AudioDeviceInfo { ChannelCount: > 0 }) ||
             (draft.AutoSwitchMicrophone && draft.OverrideRecordingRestore && RestoreInput.SelectedItem is not AudioDeviceInfo { ChannelCount: > 0 })))
        {
            Notice.Text = "Wybierz dostępne urządzenia do przywrócenia lub wyłącz nadpisywanie ról.";
            return;
        }

        if (_settings.Commit(draft))
            DialogResult = true;
        else
            Notice.Text = _settings.SaveError;
    }

    private void OnResetClick(object sender, RoutedEventArgs e)
    {
        DataContext = new AppSettings { HeadphoneSetup = _settings.Current.HeadphoneSetup };
        Notice.Text = "Po zapisaniu przywrócisz cały profil, w tym źródło, położenie radaru i wybór próbki.";
    }
}
