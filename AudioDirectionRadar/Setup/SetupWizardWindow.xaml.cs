// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.ComponentModel;
using System.Windows;
using Step = AudioDirectionRadar.Setup.SetupStep;
using AudioDirectionRadar.Settings;
using AudioDirectionRadar.UI;

namespace AudioDirectionRadar.Setup;

/// <summary>Kreator korzysta z tej samej sesji i tego samego pomiaru co panel główny.</summary>
public partial class SetupWizardWindow : Window
{
    private readonly VirtualDeviceService _devices;
    private readonly MainViewModel _panel;
    private readonly FrameworkElement[] _pages;
    private Step _step;
    private bool _currentSourceOnly;

    public SetupWizardWindow(VirtualDeviceService devices, MainViewModel panel)
    {
        _devices = devices;
        _panel = panel;
        InitializeComponent();
        _pages = [WelcomePage, InstallPage, FormatPage, RoutePage, HeadphonesPage, TestPage];
        DataContext = panel;
        _panel.PropertyChanged += OnPanelChanged;
        Closed += (_, _) => _panel.PropertyChanged -= OnPanelChanged;

        GoTo(SetupFlow.FirstStep(_panel.HeadphoneSetup, _panel.HasCable));
        Loaded += (_, _) =>
        {
            if (_step == Step.Welcome) Next.Focus();
        };
    }

    private static Visibility Display(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    private void GoTo(Step step)
    {
        _step = step;
        foreach (var page in _pages)
            page.Visibility = Display(page == _pages[(int)step]);

        bool welcome = step == Step.Welcome;
        StepNumber.Text = welcome || _currentSourceOnly
            ? "Radar Dźwięków 360" : $"Krok {(int)step} z 5  ·  Wirtualne 7.1";
        StepHeading.Text = step switch
        {
            Step.Welcome => "Chcesz włączyć 7.1 na zwykłych słuchawkach?",
            Step.Install => "Sprawdź lub zainstaluj VB-CABLE",
            Step.Format => "Ustaw 7.1 w Windows",
            Step.Route => "Skieruj dźwięk gry na kabel",
            Step.Headphones => "Wybierz słuchawki",
            _ => "Sprawdź kierunki dźwięku"
        };
        StepProgress.Visibility = Display(!welcome && !_currentSourceOnly);
        StepProgress.Value = (int)step;
        SourceSummary.Visibility = Display(step is Step.Route or Step.Headphones or Step.Test);
        Back.Visibility = Display(!welcome);
        Dismiss.Content = welcome || step == Step.Install ? "Pomiń" : "Zamknij";
        LaunchError.Text = "";
        // Zapis przed instalacją przetrwa także restart rozpoczęty przez instalator.
        _panel.RememberSetup(step == Step.Install && !_panel.HasCable
            ? SetupPrompt.ResumeInstallation : SetupPrompt.Hidden);
        UpdateActions();
        PageScroll.ScrollToTop();
        if (IsLoaded) PageScroll.Focus();
    }

    private void OnPanelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.SelectedCable) or nameof(MainViewModel.HasCable)
            or nameof(MainViewModel.CanChange) or nameof(MainViewModel.CanRestore)
            or nameof(MainViewModel.IsCapturing) or nameof(MainViewModel.IsBinaural)
            or nameof(MainViewModel.DiagFormat) or nameof(MainViewModel.Signal)
            or nameof(MainViewModel.CapabilityTesting) or nameof(MainViewModel.BinauralOutputs))
            UpdateActions();
    }

    private void UpdateActions()
    {
        bool installed = _panel.HasCable;
        bool ready = SetupFlow.IsSurround(_panel.SelectedCable);
        bool active = SetupFlow.IsConnected(_panel.SelectedCable, _panel.ActiveDevice);
        WelcomeStatus.Text = installed ? "Wykryto VB-CABLE. Zaczniesz od ustawień Windows w kroku 2."
            : "Instalacja sterownika wymaga uprawnień administratora i restartu Windows.";
        Detection.Text = installed ? "Wykryto VB-CABLE" : "Nie wykryto wyjścia VB-CABLE";
        DetectionHint.Text = installed
            ? "Sterownik jest już dostępny. W kolejnym kroku wybierzesz kabel i sprawdzisz jego format."
            : "Jeśli sterownik jest już zainstalowany, sprawdź, czy CABLE Input jest włączone, i odśwież listę.";
        InstallSteps.Visibility = Display(!installed);
        FormatStatus.Text = !installed ? "Brak kabla. Wróć do instalacji i sprawdź urządzenia."
            : _panel.SelectedCable == null ? "Wybierz z listy kabel, na który skierujesz grę."
            : ready ? "Windows udostępnia układ 7.1. Kliknij „Dalej”."
            : "Wybrany kabel nie udostępnia pełnego układu 7.1. Zmień format i kliknij „Sprawdź ponownie”.";
        FormatStatus.Foreground = (System.Windows.Media.Brush)FindResource(ready ? "Accent" : "Amber");
        FormatGuide.Text = ready ? "Opcjonalnie sprawdź ustawienia głośników" : "Jak włączyć 7.1";

        SwitchSystem.IsEnabled = ready;
        GameOnly.IsEnabled = _panel.CanChange && ready && !_panel.CanRestore;
        bool hasOutput = _panel.BinauralOutputs.Any(d => d.Id != "" && d.ChannelCount > 0);
        Monitor.IsEnabled = _panel.CanMonitor && active && (hasOutput || _panel.IsBinaural);
        MissingOutput.Visibility = Display(!hasOutput);
        ReopenCable.Visibility = Display(_panel.ActiveDevice?.Id == _panel.SelectedCable?.Id && installed);
        RouteStatus.Text = _currentSourceOnly ? ""
            : !_panel.CanChange ? "Trwa zmiana źródła…"
            : active && _panel.CanRestore ? "Domyślne wyjścia zmieniono na czas nasłuchu."
            : active && _step != Step.Route ? ""
            : active && _panel.HasSignal ? "Sygnał na kablu. Przejdź do wyboru słuchawek."
            : active ? "Kabel połączony. Włącz dźwięk w grze, aby zobaczyć sygnał."
            : !ready ? "Wróć do kroku 2 i sprawdź format kabla."
            : _panel.CanRestore ? "Przywróć urządzenia przed zmianą sposobu połączenia."
            : _step == Step.Route ? "Wybierz jeden ze sposobów połączenia powyżej."
            : "Utracono połączenie z kablem. Wróć do kroku 3.";
        FinishHint.Text = _currentSourceOnly ? ""
            : _panel.CanRestore
                ? "Po grze kliknij „Zatrzymaj”, aby przywrócić urządzenia. Przy kolejnym uruchomieniu przełącz kabel ponownie lub włącz automatykę w ustawieniach."
                : "Jeśli przypiszesz kabel do gry, Windows może zapamiętać wybór. Aby cofnąć zmianę, wybierz wyjście domyślne w grze lub mikserze.";

        Next.Content = _step switch
        {
            Step.Welcome => "Skonfiguruj 7.1",
            Step.Install when !installed => "Wznów po restarcie",
            Step.Headphones when !_panel.IsBinaural => "Dalej bez odsłuchu",
            Step.Test => "Przejdź do radaru",
            _ => "Dalej"
        };
        Next.IsEnabled = SetupFlow.CanContinue(_step, ready, active, _currentSourceOnly, _panel.CapabilityTesting);
        if (_step == Step.Test && _panel.CapabilityTesting)
            Next.Content = "Trwa pomiar…";
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        if (!_panel.CanChange || !Next.IsEnabled) return;
        switch (_step)
        {
            case Step.Welcome:
                GoTo(SetupFlow.DriverStep(_panel.HasCable));
                break;
            case Step.Install:
                if (_panel.HasCable) GoTo(Step.Format);
                else if (_panel.RememberSetup(SetupPrompt.ResumeInstallation)) Close();
                break;
            case Step.Format:
                GoTo(Step.Route);
                break;
            case Step.Route:
                GoTo(Step.Headphones);
                break;
            case Step.Headphones:
                GoTo(Step.Test);
                break;
            case Step.Test:
                DialogResult = true;
                break;
        }
    }

    private void OnBackClick(object sender, RoutedEventArgs e)
    {
        if (_currentSourceOnly)
        {
            _currentSourceOnly = false;
            GoTo(Step.Welcome);
        }
        else if (_step != Step.Welcome)
            GoTo(_step == Step.Format && _panel.HasCable ? Step.Welcome : _step - 1);
    }

    private void OnDismissClick(object sender, RoutedEventArgs e)
    {
        _panel.RememberSetup(SetupPrompt.Hidden);
        Close();
    }

    private void OnCurrentSourceClick(object sender, RoutedEventArgs e)
    {
        _currentSourceOnly = true;
        GoTo(Step.Test);
    }

    private void OnRestoreClick(object sender, RoutedEventArgs e)
    {
        if (!_panel.RestoreCommand.CanExecute(null)) return;
        if (!_currentSourceOnly && _step is Step.Test or Step.Headphones)
            GoTo(Step.Route);
        _panel.RestoreCommand.Execute(null);
    }

    private async void OnGameOnlyClick(object sender, RoutedEventArgs e) => await _panel.ListenToGameAsync();

    private void OnDetectClick(object sender, RoutedEventArgs e)
    {
        _panel.RefreshDevicesCommand.Execute(null);
        UpdateActions();
        if (_step == Step.Install && _panel.HasCable)
            _panel.RememberSetup(SetupPrompt.Hidden);
    }

    private void OnOpenDownloadClick(object sender, RoutedEventArgs e) =>
        LaunchError.Text = _devices.OpenVbCableDownloadPage() ? "" : "Otwórz w przeglądarce " + VirtualDeviceService.VbCableDownloadUrl;

    private void OnOpenSoundPanelClick(object sender, RoutedEventArgs e) =>
        LaunchError.Text = _devices.OpenSoundControlPanel() ? "" : "Naciśnij Win + R, wpisz mmsys.cpl i naciśnij Enter.";

    private void OnOpenSpatialClick(object sender, RoutedEventArgs e) =>
        LaunchError.Text = _devices.OpenSpatialSoundSettings() ? "" : "Otwórz Ustawienia → System → Dźwięk.";

    private void OnOpenMixerClick(object sender, RoutedEventArgs e) =>
        LaunchError.Text = _devices.OpenVolumeMixer() ? "" : "Otwórz Ustawienia → System → Dźwięk i wybierz mikser lub preferencje głośności aplikacji.";
}
