using System.ComponentModel;
using System.Windows;
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Settings;
using AudioDirectionRadar.UI;

namespace AudioDirectionRadar.Setup;

/// <summary>Kreator korzysta z tej samej sesji i tego samego pomiaru co panel główny.</summary>
public partial class SetupWizardWindow : Window
{
    private enum Step { Welcome, Install, Format, Route, Headphones, Test }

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

        bool resume = _panel.HeadphoneSetup == SetupPrompt.ResumeInstallation;
        GoTo(resume ? (_panel.HasCable ? Step.Format : Step.Install) : Step.Welcome);
    }

    private static Visibility Display(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;

    private static bool IsSurround(AudioDeviceInfo? device)
    {
        if (device is not { ChannelCount: 8 }) return false;
        var layout = ChannelMapper.BuildLayout(device.ChannelCount, device.ChannelMask);
        return ChannelMapper.ClassifyTopology(layout) == InputTopology.RealSurround71;
    }

    private bool CableActive => _panel.SelectedCable is { } cable &&
        _panel.ActiveDevice is { } active && active.Id == cable.Id && IsSurround(active);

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
            or nameof(MainViewModel.DiagFormat))
            UpdateActions();
    }

    private void UpdateActions()
    {
        bool installed = _panel.HasCable;
        bool ready = IsSurround(_panel.SelectedCable);
        bool active = CableActive;
        WelcomeStatus.Text = installed ? "Wykryto VB-CABLE. Możesz pominąć instalację."
            : "Instalacja sterownika wymaga uprawnień administratora i restartu Windows.";
        Detection.Text = installed ? "Wykryto VB-CABLE" : "Nie wykryto wyjścia VB-CABLE";
        DetectionHint.Text = installed
            ? "Sterownik jest już dostępny. W kolejnym kroku wybierzesz kabel i sprawdzisz jego format."
            : "Jeśli sterownik jest już zainstalowany, sprawdź, czy CABLE Input jest włączone, i odśwież listę.";
        InstallSteps.Visibility = Display(!installed);
        FormatStatus.Text = !installed ? "Brak kabla. Wróć do instalacji i sprawdź urządzenia."
            : _panel.SelectedCable == null ? "Wybierz z listy kabel, na który skierujesz grę."
            : ready ? "Windows udostępnia układ 7.1. Możesz przejść dalej."
            : "Brakuje układu 7.1 z osobnymi bokami i tyłem. Zmień format i kliknij „Sprawdź ponownie”.";
        FormatStatus.Foreground = (System.Windows.Media.Brush)FindResource(ready ? "Accent" : "Amber");

        SwitchSystem.IsEnabled = ready;
        GameOnly.IsEnabled = _panel.CanChange && ready && !_panel.CanRestore;
        Monitor.IsEnabled = _panel.CanMonitor && active;
        RouteStatus.Text = _currentSourceOnly ? ""
            : !_panel.CanChange ? "Trwa zmiana źródła…"
            : active ? (_panel.CanRestore ? "Kabel jest domyślnym wyjściem Windows do zatrzymania nasłuchu."
                : "Radar odbiera 7.1 z kabla. Sprawdź sygnał po włączeniu gry.")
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
        Next.IsEnabled = _step switch
        {
            Step.Format => ready,
            Step.Route or Step.Headphones => active,
            _ => true
        };
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        if (!_panel.CanChange || !Next.IsEnabled) return;
        switch (_step)
        {
            case Step.Welcome:
                GoTo(_panel.HasCable ? Step.Format : Step.Install);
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
                Close();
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
