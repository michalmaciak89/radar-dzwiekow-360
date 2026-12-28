// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using System.Windows;
using System.Windows.Threading;
using AudioDirectionRadar.Analysis;
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Diagnostics;
using AudioDirectionRadar.Output;
using AudioDirectionRadar.Overlay;
using AudioDirectionRadar.Settings;
using AudioDirectionRadar.Setup;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace AudioDirectionRadar.UI;

/// <summary>Stan panelu i kreatora. Zmiany trasy dźwięku wykonujemy w jednej kolejności na wątku UI.</summary>
public sealed class MainViewModel : ViewModelBase
{
    private readonly ILogger<MainViewModel> _logger;
    private readonly SettingsService _settings;
    private readonly AudioCaptureService _capture;
    private readonly AnalysisEngine _engine;
    private readonly VirtualDeviceService _virtual;
    private readonly BinauralOutputService _binaural;
    private readonly RadarViewModel _radar;
    private readonly RadarOverlayWindow _overlay;
    private readonly DebugMetrics _metrics;
    private readonly IServiceProvider _services;
    private readonly AudioRouteSession _routes;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(200) };
    private readonly RadarSnapshot _snapshot = new(16);
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private AppSettings Settings => _settings.Current;
    private AppSettings? _applied;
    private bool _refreshing, _busy, _running, _initialized, _binauralEnabled, _targetReady;
    private bool _overlayVisible, _testing;
    private long _testStart;
    private string? _error, _monitorError;
    private string _verdict = "", _recommendation = "", _targetStatus = "", _activeName = "Brak źródła";
    private string _format = "—", _signal = "", _metricsText = "", _levels = "", _monitorStatus = "";
    private double _progress;
    private AudioDeviceInfo? _device, _output, _cable;
    private AudioDeviceInfo? _observed;
    private static AudioDeviceInfo Choice(string id, string name) => new(id, name, false, 0, 0, 0, "", 0);

    public MainViewModel(ILogger<MainViewModel> logger, SettingsService settings, AudioCaptureService capture,
        AnalysisEngine engine, VirtualDeviceService virtualDevices, BinauralOutputService binaural,
        RadarViewModel radarViewModel, RadarOverlayWindow overlay, DebugMetrics metrics, IServiceProvider services)
    {
        _logger = logger;
        _settings = settings;
        _capture = capture;
        _engine = engine;
        _virtual = virtualDevices;
        _binaural = binaural;
        _radar = radarViewModel;
        _overlay = overlay;
        _metrics = metrics;
        _services = services;
        _routes = new AudioRouteSession(_virtual.GetDefaults, _virtual.TrySetDefaults);
        StartCommand = new RelayCommand(async () => await StartCaptureAsync(), () => !_busy && !_running);
        StopCommand = new RelayCommand(async () => await StopCaptureAsync(), () => !_busy && (_running || _routes.Active));
        RefreshDevicesCommand = new RelayCommand(RefreshDevices, () => !_busy);
        RestartCommand = new RelayCommand(async () => await StartCaptureAsync(reopen: true), () => !_busy && _running);
        ToggleOverlayCommand = new RelayCommand(() => SetOverlay(!_overlayVisible, true));
        OpenSettingsCommand = new RelayCommand(OpenSettings, () => !_busy);
        OpenSetupWizardCommand = new RelayCommand(OpenSetupWizard, () => !_busy);
        RunCapabilityTestCommand = new RelayCommand(ToggleTest, () => _running && !_busy);
        LoadTargetCommand = new RelayCommand(LoadTarget);
        ClearTargetCommand = new RelayCommand(ClearTarget, () => !string.IsNullOrEmpty(Settings.TargetPath));
        AcceptWarningCommand = new RelayCommand(() =>
        {
            Settings.GameRulesWarningAccepted = true;
            Save();
            OnPropertyChanged(nameof(ShowGameWarning));
        });
        SwitchCableCommand = new RelayCommand(async () => await UseCableAsync(), () => !_busy && _cable != null && !_routes.Active);
        RestoreCommand = new RelayCommand(async () => await StartCaptureAsync(returnToWindows: true),
            () => !_busy && _routes.Active);
        _timer.Tick += (_, _) => Tick();
    }

    public RelayCommand StartCommand { get; }
    public RelayCommand StopCommand { get; }
    public RelayCommand RestartCommand { get; }
    public RelayCommand RefreshDevicesCommand { get; }
    public RelayCommand ToggleOverlayCommand { get; }
    public RelayCommand OpenSettingsCommand { get; }
    public RelayCommand OpenSetupWizardCommand { get; }
    public RelayCommand RunCapabilityTestCommand { get; }
    public RelayCommand LoadTargetCommand { get; }
    public RelayCommand ClearTargetCommand { get; }
    public RelayCommand AcceptWarningCommand { get; }
    public RelayCommand SwitchCableCommand { get; }
    public RelayCommand RestoreCommand { get; }
    public IReadOnlyList<AudioDeviceInfo> Devices { get; private set; } = [];
    public IReadOnlyList<AudioDeviceInfo> BinauralOutputs { get; private set; } = [];
    public IReadOnlyList<AudioDeviceInfo> Cables { get; private set; } = [];
    public bool CanChange => !_busy;
    public bool IsCapturing => _running;
    public bool ShowStart => !_running;
    public bool CanMonitor => _running && !_busy;
    public bool ShowGameWarning => !Settings.GameRulesWarningAccepted;
    public bool OverlayVisible => _overlayVisible;
    public string OverlayAction => _overlayVisible ? "Ukryj radar" : "Pokaż radar";
    public string StatusText => _busy ? "Zmiana źródła…" : _capture.Status.Label();
    public string ActiveName => _activeName;
    public string DiagFormat => _format;
    public string Signal => _signal;
    public bool HasSignal { get; private set; }
    public string MetricsText => _metricsText;
    public string Levels => _levels;
    public string? ErrorText => _settings.SaveError ?? _error;
    public bool HasError => !string.IsNullOrEmpty(ErrorText);
    public bool CanRestore => _routes.Active;
    public bool HasCable => Cables.Count > 0;
    internal AudioDeviceInfo? ActiveDevice => _running ? _observed : null;
    internal SetupPrompt HeadphoneSetup => Settings.HeadphoneSetup;

    internal bool RememberSetup(SetupPrompt prompt)
    {
        if (Settings.HeadphoneSetup == prompt && _settings.SaveError is null) return true;
        Settings.HeadphoneSetup = prompt;
        Save();
        return _settings.SaveError is null;
    }

    public bool NeedsMonitoring => _running && !_binaural.IsActive && _capture.CurrentDevice is { } d &&
        VirtualDeviceService.IsVirtualName(d.FriendlyName);
    public string MonitoringInfo => $"Żądany bufor wyjścia {_binaural.OutputBufferMs:0} ms. Odsłuch zwiększa opóźnienie.";
    public string BinauralStatus => _monitorStatus;
    public bool CapabilityTesting => _testing;
    public string TestAction => _testing ? "Przerwij test" : "Sprawdź kanały";
    public string CapabilityVerdict => _verdict;
    public string CapabilityRecommendation => _recommendation;
    public double CapabilityProgress => _progress;
    public string TargetStatus => _targetStatus;
    public bool TargetReady => _targetReady;
    public bool CanFilterTarget => TargetReady && TargetEnabled;
    public bool HasTarget => Settings.TargetPath is not null;
    public string SourceHint => Settings.AutoSwitchDefaultDevice
        ? _device?.Id != "" ? "Automatyka VB-CABLE działa tylko dla domyślnego urządzenia Windows."
            : Settings.AutoSwitchMicrophone ? "Automatyka VB-CABLE obejmuje wyjście i mikrofon."
                                          : "Automatyka VB-CABLE obejmuje tylko wyjście."
        : "Wybierz urządzenie, na którym gra odtwarza dźwięk.";

    public AudioDeviceInfo? SelectedDevice
    {
        get => _device;
        set
        {
            if (_busy || _refreshing || value is null || value.Id == _device?.Id)
                return;
            _device = value;
            Settings.SelectedDeviceId = value.Id == "" ? null : value.Id;
            Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(SourceHint));
            ClearTest();
            if (_running)
                _ = StartCaptureAsync();
        }
    }

    public AudioDeviceInfo? SelectedCable
    {
        get => _cable;
        set
        {
            if (_busy || _refreshing || value is null || !SetProperty(ref _cable, value))
                return;
            SwitchCableCommand.RaiseCanExecuteChanged();
        }
    }

    public AudioDeviceInfo? SelectedBinauralOutput
    {
        get => _output;
        set
        {
            if (_busy || _refreshing || value is null || value.Id == _output?.Id)
                return;
            _output = value;
            Settings.BinauralOutputDeviceId = value.Id == "" ? null : value.Id;
            OnPropertyChanged();
            if (_binauralEnabled && _running)
                SetMonitoring(true);
            else
                Save();
        }
    }

    public bool IsBinaural
    {
        get => _binauralEnabled;
        set
        {
            if (!_busy && value != _binauralEnabled)
                SetMonitoring(value);
        }
    }

    public bool TargetEnabled
    {
        get => Settings.TargetEnabled;
        set
        {
            if (value == TargetEnabled || (value && !TargetReady))
                return;
            Settings.TargetEnabled = value;
            if (!value) Settings.TargetOnlyMode = false;
            ApplyTargetOptions();
            Save();
        }
    }
    public bool TargetOnly
    {
        get => Settings.TargetOnlyMode;
        set
        {
            if (value == TargetOnly || (value && !CanFilterTarget))
                return;
            Settings.TargetOnlyMode = value;
            _engine.SetTargetOnly(value);
            OnPropertyChanged();
            Save();
        }
    }
    public double TargetThreshold
    {
        get => Settings.TargetThreshold;
        set
        {
            if (Settings.TargetThreshold == (float)value)
                return;
            Settings.TargetThreshold = (float)value;
            _engine.SetTargetThreshold((float)value);
            OnPropertyChanged();
            Save();
        }
    }
    public double TargetHoldSeconds
    {
        get => Settings.TargetHoldSeconds;
        set
        {
            if (Settings.TargetHoldSeconds == value)
                return;
            Settings.TargetHoldSeconds = value;
            _engine.SetTargetHold(value);
            OnPropertyChanged();
            Save();
        }
    }

    private void Save()
    {
        _settings.Save();
        OnPropertyChanged(nameof(ErrorText));
        OnPropertyChanged(nameof(HasError));
    }

    public async void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        _engine.Start();
        _settings.Changed += OnSettingsChanged;
        _capture.CaptureError += (_, _) => _dispatcher.InvokeAsync(() =>
        {
            if (!_busy && _capture.Status == CaptureStatus.Error)
                SetError("Przerwano nasłuch. Sprawdź urządzenie i spróbuj ponownie.");
        });
        _capture.RestartFailed += (_, _) => _dispatcher.InvokeAsync(() =>
        {
            if (_busy || _capture.Status != CaptureStatus.Error) return;
            _binaural.Stop();
            RestoreDefaultDevice(rollback: true);
            RefreshDevices();
            NotifyState();
        });
        ApplyProfile(Settings);
        _timer.Start();
        await StartCaptureAsync();
        if (HeadphoneSetup != SetupPrompt.Hidden && Application.Current?.MainWindow is { IsVisible: true })
            ShowSetupWizard();
    }

    private async void OnSettingsChanged(object? sender, AppSettings next)
    {
        var old = _applied;
        if (ReferenceEquals(old, next)) return;
        OnPropertyChanged(nameof(ErrorText));
        OnPropertyChanged(nameof(HasError));
        bool restart = old != null && _running &&
            (next.SelectedDeviceId != old.SelectedDeviceId || next.AutoSwitchDefaultDevice != old.AutoSwitchDefaultDevice ||
             next.AutoSwitchMicrophone != old.AutoSwitchMicrophone || next.CableDeviceId != old.CableDeviceId);
        bool monitoringChanged = old?.ListeningMode != next.ListeningMode || old?.BinauralOutputDeviceId != next.BinauralOutputDeviceId;
        ApplyProfile(next);
        if (restart)
            await StartCaptureAsync();
        else if (monitoringChanged)
            SetMonitoring(_running && _binauralEnabled);
    }

    private void ApplyProfile(AppSettings profile)
    {
        var previous = _applied;
        _applied = profile;
        _engine.UpdateParameters(profile.ToAnalysisParameters());
        _radar.ApplySettings(profile);
        _binauralEnabled = profile.ListeningMode == ListeningMode.Binaural;
        if (previous?.TargetPath != profile.TargetPath)
        {
            if (profile.TargetPath is { } path) _engine.LoadTarget(path);
            else _engine.ClearTarget();
        }
        ApplyTargetOptions();
        RefreshDevices();
        // Przy pierwszym starcie pokaż radar dopiero po zamknięciu kreatora.
        if (previous != null || profile.HeadphoneSetup == SetupPrompt.Hidden)
            SetOverlay(profile.OverlayVisible, false);
        OnPropertyChanged(nameof(TargetThreshold));
        OnPropertyChanged(nameof(TargetHoldSeconds));
        OnPropertyChanged(nameof(IsBinaural));
        OnPropertyChanged(nameof(ShowGameWarning));
        OnPropertyChanged(nameof(HasTarget));
        ClearTargetCommand.RaiseCanExecuteChanged();
        Tick();
    }

    private void ApplyTargetOptions()
    {
        _engine.SetTargetEnabled(TargetEnabled);
        _engine.SetTargetOnly(TargetOnly);
        _engine.SetTargetHold(TargetHoldSeconds);
        _engine.SetTargetThreshold((float)TargetThreshold);
        OnPropertyChanged(nameof(TargetEnabled));
        OnPropertyChanged(nameof(TargetOnly));
        OnPropertyChanged(nameof(CanFilterTarget));
    }

    private void SetError(string? error)
    {
        _error = error;
        OnPropertyChanged(nameof(ErrorText));
        OnPropertyChanged(nameof(HasError));
    }

    private void NotifyState()
    {
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(CanChange));
        OnPropertyChanged(nameof(CanMonitor));
        OnPropertyChanged(nameof(IsCapturing));
        OnPropertyChanged(nameof(ShowStart));
        OnPropertyChanged(nameof(CanRestore));
        OnPropertyChanged(nameof(NeedsMonitoring));
        StartCommand.RaiseCanExecuteChanged();
        StopCommand.RaiseCanExecuteChanged();
        RefreshDevicesCommand.RaiseCanExecuteChanged();
        RestartCommand.RaiseCanExecuteChanged();
        OpenSettingsCommand.RaiseCanExecuteChanged();
        OpenSetupWizardCommand.RaiseCanExecuteChanged();
        SwitchCableCommand.RaiseCanExecuteChanged();
        RestoreCommand.RaiseCanExecuteChanged();
        RunCapabilityTestCommand.RaiseCanExecuteChanged();
    }

    private async Task UseCableAsync()
    {
        if (_cable is not { } cable) return;
        await StartCaptureAsync(cable);
    }

    // Gra ma własne przypisanie wyjścia. Nie zmieniaj domyślnych urządzeń Windows.
    internal Task ListenToGameAsync() =>
        !_routes.Active && _cable is { } cable ? StartCaptureAsync(gameCable: cable) : Task.CompletedTask;

    private async Task StartCaptureAsync(AudioDeviceInfo? manual = null, bool returnToWindows = false,
        bool reopen = false, AudioDeviceInfo? gameCable = null)
    {
        if (_busy) return;
        _busy = true;
        SetError(null);
        ClearTest();
        NotifyState();
        try
        {
            _binaural.Stop();
            _monitorError = null;
            await _capture.StopAsync();
            _running = false;
            if (!reopen && !_routes.Restore(Settings, rollback: true))
                throw new InvalidOperationException("Nie udało się przywrócić urządzeń Windows. Spróbuj ponownie.");

            string? id = manual == null ? gameCable?.Id ?? Settings.SelectedDeviceId : null;
            string? expectedCable = gameCable?.Id;
            bool automatic = !reopen && !returnToWindows && manual is null && id is null && Settings.AutoSwitchDefaultDevice;
            if (manual != null || automatic)
            {
                var cable = manual ?? VirtualDeviceService.SelectCable(_capture.GetRenderDevices(), Settings.CableDeviceId)
                    ?? throw new InvalidOperationException("Brak jednoznacznego wyjścia VB-CABLE. Wybierz je w kreatorze lub wyłącz automatykę.");
                string? mic = null;
                if (automatic && Settings.AutoSwitchMicrophone)
                    mic = _virtual.FindVbCableCaptureId() ??
                        throw new InvalidOperationException("Nie znaleziono jednego mikrofonu VB-CABLE. Wyłącz przełączanie mikrofonu.");
                _routes.Start(cable.Id, mic, manual is not null);
                expectedCable = cable.Id;
            }

            await _capture.StartAsync(id);
            if (expectedCable != null && !string.Equals(expectedCable, _capture.CurrentDevice?.Id, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Windows nie udostępnił wybranego kabla. Sprawdź urządzenia odtwarzania.");
            if ((manual ?? gameCable) is { } selectedCable)
            {
                Settings.CableDeviceId = selectedCable.Id;
                Settings.SelectedDeviceId = gameCable?.Id;
                Save();
            }
            _running = true;
            _observed = _capture.CurrentDevice;
            if (_binauralEnabled)
                SetMonitoring(true);
            RefreshDevices();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nie udało się rozpocząć nasłuchu.");
            _binaural.Stop();
            await _capture.StopAsync();
            _running = false;
            _observed = null;
            SetError(ex is InvalidOperationException && ex.Source == typeof(MainViewModel).Assembly.GetName().Name ? ex.Message :
                "Nie można rozpocząć nasłuchu. Odśwież urządzenia i wybierz dostępne źródło.");
            RestoreDefaultDevice(rollback: true);
            RefreshDevices();
        }
        finally
        {
            _busy = false;
            NotifyState();
            Tick();
        }
    }

    private async Task StopCaptureAsync()
    {
        if (_busy) return;
        _busy = true;
        ClearTest();
        NotifyState();
        try
        {
            _binaural.Stop();
            await _capture.StopAsync();
            _running = false;
            _observed = null;
            SetError(null);
        }
        finally
        {
            RestoreDefaultDevice();
            _busy = false;
            RefreshDevices();
            NotifyState();
            Tick();
        }
    }

    public void RestoreDefaultDevice(bool rollback = false)
    {
        if (!_routes.Restore(Settings, rollback))
            SetError("Nie przywrócono wszystkich urządzeń Windows. Użyj przycisku „Przywróć urządzenia”.");
    }

    private void SetMonitoring(bool requested)
    {
        if (requested)
        {
            _binauralEnabled = _binaural.Start(Settings.BinauralOutputDeviceId);
            _monitorError = _binaural.LastError;
        }
        else
        {
            _binaural.Stop();
            _binauralEnabled = false;
            _monitorError = null;
        }
        Settings.ListeningMode = _binauralEnabled ? ListeningMode.Binaural : ListeningMode.RadarOnly;
        Save();
        OnPropertyChanged(nameof(IsBinaural));
        OnPropertyChanged(nameof(NeedsMonitoring));
        UpdateMonitorStatus();
    }

    private void UpdateMonitorStatus()
    {
        string status = _binaural.IsActive
            ? $"Odsłuch • {_binaural.ActiveOutputName} · bufor {_binaural.BufferedMs:0} ms · błędy {_binaural.RenderErrors}"
            : _monitorError ?? (_binauralEnabled ? "Odsłuch włączy się razem z nasłuchem." : "Tylko radar · bez dodatkowego opóźnienia odsłuchu");
        SetProperty(ref _monitorStatus, status, nameof(BinauralStatus));
    }

    private static AudioDeviceInfo SelectOrMissing(List<AudioDeviceInfo> list, string? id)
    {
        var match = list.FirstOrDefault(d => d.Id == (id ?? ""));
        if (match != null) return match;
        var missing = Choice(id!, "Zapisane urządzenie jest niedostępne");
        list.Add(missing);
        return missing;
    }

    private void RefreshDevices()
    {
        _refreshing = true;
        try
        {
            var devices = _capture.GetRenderDevices();
            var options = new List<AudioDeviceInfo> { Choice("", "Domyślne urządzenie Windows") };
            options.AddRange(devices);
            // WPF przechowuje także wewnętrzny indeks zaznaczenia. Przed podmianą
            // list jawnie usuń stary wybór bez zapisywania wartości przejściowych.
            var cableId = _cable?.Id ?? Settings.CableDeviceId;
            _device = _output = _cable = null;
            OnPropertyChanged(nameof(SelectedDevice));
            OnPropertyChanged(nameof(SelectedBinauralOutput));
            OnPropertyChanged(nameof(SelectedCable));
            var selected = SelectOrMissing(options, Settings.SelectedDeviceId);
            Devices = options;
            Cables = devices.Where(d => VirtualDeviceService.IsVbCable(d.FriendlyName)).ToArray();
            var cable = VirtualDeviceService.SelectCable(Cables, cableId) ??
                     (Cables.Count == 1 ? Cables[0] : null);
            var outputs = new List<AudioDeviceInfo> { Choice("", "Automatycznie · inne wyjście fizyczne") };
            outputs.AddRange(devices.Where(d => !VirtualDeviceService.IsVirtualName(d.FriendlyName)));
            var output = SelectOrMissing(outputs, Settings.BinauralOutputDeviceId);
            BinauralOutputs = outputs;
            OnPropertyChanged(nameof(Devices));
            OnPropertyChanged(nameof(Cables));
            OnPropertyChanged(nameof(HasCable));
            OnPropertyChanged(nameof(BinauralOutputs));
            _device = selected;
            _output = output;
            _cable = cable;
            OnPropertyChanged(nameof(SelectedDevice));
            OnPropertyChanged(nameof(SelectedCable));
            OnPropertyChanged(nameof(SelectedBinauralOutput));
            OnPropertyChanged(nameof(SourceHint));
            SwitchCableCommand.RaiseCanExecuteChanged();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Nie odczytano urządzeń.");
            SetError("Nie udało się odczytać urządzeń. Sprawdź usługę dźwięku Windows.");
        }
        finally { _refreshing = false; }
    }

    private void SetOverlay(bool show, bool persist)
    {
        if (show == _overlayVisible) return;
        if (show) _overlay.Show();
        else _overlay.Hide();
        _overlayVisible = show;
        OnPropertyChanged(nameof(OverlayVisible));
        OnPropertyChanged(nameof(OverlayAction));
        if (persist)
        {
            Settings.OverlayVisible = show;
            Save();
        }
    }

    private void OpenSettings()
    {
        var window = _services.GetRequiredService<SettingsWindow>();
        window.Owner = Application.Current.MainWindow;
        window.ShowDialog();
    }

    private void OpenSetupWizard()
    {
        RefreshDevices();
        ShowSetupWizard();
    }

    private void ShowSetupWizard()
    {
        // Nakładka "zawsze na wierzchu" nie może zasłaniać kroków kreatora.
        bool restoreOverlay = Settings.OverlayVisible;
        bool showRadar = false;
        SetOverlay(false, false);
        try
        {
            var window = _services.GetRequiredService<SetupWizardWindow>();
            window.Owner = Application.Current.MainWindow;
            showRadar = window.ShowDialog() == true;
        }
        finally
        {
            if (!_dispatcher.HasShutdownStarted)
            {
                SetOverlay(restoreOverlay || showRadar, showRadar && !restoreOverlay);
                RefreshDevices();
            }
        }
    }

    private void ToggleTest()
    {
        if (_testing)
        {
            ClearTest("Test przerwany.");
            return;
        }
        if (!_engine.StartCapabilityTest()) return;
        _testStart = Environment.TickCount64;
        _testing = true;
        SetProperty(ref _progress, 0, nameof(CapabilityProgress));
        SetProperty(ref _verdict, "Trwa pomiar. Odtwórz sygnał kolejno w każdym głośniku.", nameof(CapabilityVerdict));
        SetProperty(ref _recommendation, "", nameof(CapabilityRecommendation));
        OnPropertyChanged(nameof(TestAction));
        OnPropertyChanged(nameof(CapabilityTesting));
    }

    private void ClearTest(string verdict = "", string recommendation = "")
    {
        _engine.CancelCapabilityTest();
        _testing = false;
        SetProperty(ref _progress, 0, nameof(CapabilityProgress));
        SetProperty(ref _verdict, verdict, nameof(CapabilityVerdict));
        SetProperty(ref _recommendation, recommendation, nameof(CapabilityRecommendation));
        OnPropertyChanged(nameof(TestAction));
        OnPropertyChanged(nameof(CapabilityTesting));
    }

    private void LoadTarget()
    {
        var dialog = new OpenFileDialog { Title = "Wybierz szukany dźwięk", Filter = "Nagrania WAV i MP3|*.wav;*.mp3" };
        if (dialog.ShowDialog() != true) return;
        _engine.LoadTarget(dialog.FileName);
        Settings.TargetPath = dialog.FileName;
        Settings.TargetEnabled = true;
        TargetChanged();
    }

    private void ClearTarget()
    {
        _engine.ClearTarget();
        Settings.TargetPath = null;
        Settings.TargetEnabled = false;
        Settings.TargetOnlyMode = false;
        TargetChanged();
    }

    private void TargetChanged()
    {
        ClearTargetCommand.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(HasTarget));
        ApplyTargetOptions();
        Save();
        Tick();
    }

    private void Tick()
    {
        if (_busy) return;
        bool running = _capture.Status == CaptureStatus.Running;
        var device = running ? _capture.CurrentDevice : null;
        if (_running != running || !ReferenceEquals(_observed, device))
        {
            _running = running;
            _observed = device;
            ClearTest();
            if (running)
            {
                SetError(null);
                RefreshDevices();
                if (_binauralEnabled && !_binaural.IsActive)
                    SetMonitoring(true);
            }
            else
                _binaural.Stop();
            NotifyState();
        }
        if (_testing)
        {
            SetProperty(ref _progress, _engine.CapabilityProgress, nameof(CapabilityProgress));
            if (!_engine.Testing) ClearTest();
            else if (_engine.CapabilityReady)
            {
                var result = _engine.EvaluateCapability();
                ClearTest(result?.Summary ?? "Test przerwany.", result?.Recommendation ?? "");
            }
            else if (Environment.TickCount64 - _testStart > 15000)
                ClearTest("Brak wystarczającej liczby próbek. Włącz dźwięk i powtórz test.");
        }

        var snap = running ? _engine.ReadSnapshot(_snapshot) : null;
        SetProperty(ref _activeName, device?.FriendlyName ?? "Brak aktywnego źródła", nameof(ActiveName));
        SetProperty(ref _format, device == null ? "—" :
            $"{_engine.CurrentModeName} · {device.ChannelCount} kan. · {device.SampleRate / 1000d:0.##} kHz · {device.BitsPerSample} bit", nameof(DiagFormat));
        HasSignal = snap != null && snap.ChannelPeak.ContainsAnyExceptInRange(0f, 0.0001f);
        if (SetProperty(ref _signal, !running ? "" : HasSignal ? "Jest sygnał" : "Brak sygnału", nameof(Signal)))
            OnPropertyChanged(nameof(HasSignal));
        SetProperty(ref _metricsText, $"Klatki/s {_metrics.RenderFps:0}    ·    Długość bloku {(snap == null ? 0 : _metrics.CaptureLatencyMs):0.#} ms    ·    Bloki/s {(snap == null ? 0 : _metrics.BuffersPerSecond):0}", nameof(MetricsText));
        SetProperty(ref _levels, FormatLevels(snap, _capture.CurrentLayout), nameof(Levels));
        if (running && _binauralEnabled && !_binaural.IsActive && _binaural.LastError is { } failure)
        {
            _monitorError = failure;
            _binauralEnabled = false;
            Settings.ListeningMode = ListeningMode.RadarOnly;
            Save();
            OnPropertyChanged(nameof(IsBinaural));
            OnPropertyChanged(nameof(NeedsMonitoring));
        }
        UpdateMonitorStatus();

        if (_engine.TargetLoadError != null && TargetEnabled)
        {
            Settings.TargetEnabled = Settings.TargetOnlyMode = false;
            ApplyTargetOptions();
            Save();
        }
        if (SetProperty(ref _targetReady, _engine.IsTargetLoaded, nameof(TargetReady)))
            OnPropertyChanged(nameof(CanFilterTarget));
        string target = "Wczytaj nagranie, aby wyróżnić jego źródło.";
        if (_engine.TargetName is string name)
        {
            target = name + (!running && TargetEnabled ? " · oczekuje na nasłuch" : TargetEnabled ? " · wykrywanie włączone" : " · wykrywanie wyłączone");
            if (TargetEnabled && snap is { TargetDetected: true })
                target = $"{name} · podobieństwo {snap.TargetConfidence:P0} · {snap.TargetAngleDegrees:0}° · trafienia {snap.TargetCount}";
        }
        else if (Settings.TargetPath is { } path)
            target = _engine.TargetLoadError ?? $"Wczytywanie pliku {Path.GetFileName(path)}…";
        SetProperty(ref _targetStatus, target, nameof(TargetStatus));
    }

    private static string FormatLevels(RadarSnapshot? snap, ChannelLayout? layout)
    {
        if (snap == null || layout == null)
            return "Oczekiwanie na dane z urządzenia.";
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < Math.Min(snap.ChannelCount, layout.ChannelCount); i++)
        {
            if (i > 0) text.AppendLine();
            text.Append($"{ChannelMapper.Label(layout.IndexToPosition[i], i),-16} {snap.ChannelRms[i],7:0.0000}    {snap.ChannelPeak[i],7:0.0000}");
        }
        return text.ToString();
    }
}
