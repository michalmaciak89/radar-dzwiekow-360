// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Analysis;
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Diagnostics;
using AudioDirectionRadar.Settings;
using AudioDirectionRadar.UI;

namespace AudioDirectionRadar.Overlay;

/// <summary>
/// View model bridging the overlay window to the audio/analysis services. Holds
/// the observable overlay properties (size, opacity, lock, click-through,
/// position) and produces the per-frame <see cref="RadarVisualState"/> the
/// renderer needs. The window owns the render loop and pulls
/// <see cref="GetSnapshot"/> each tick (specification §10).
/// </summary>
public sealed class RadarViewModel : ViewModelBase
{
    private readonly AnalysisEngine _engine;
    private readonly AudioCaptureService _capture;
    private readonly DebugMetrics _metrics;
    private readonly RadarSnapshot _snapshot = new(16);
    private readonly RadarVisualState _state = new();

    private double _overlaySize = 320;
    private double _overlayOpacity = 0.85;
    private bool _isLocked;
    private bool _isClickThrough;
    private bool _alwaysOnTop = true;
    private bool _showFps;
    private bool _showDebug;
    private bool _showCenterInfo = true;
    private double _left = 80;
    private double _top = 80;

    public RadarViewModel(AnalysisEngine engine, AudioCaptureService capture, DebugMetrics metrics)
    {
        _engine = engine;
        _capture = capture;
        _metrics = metrics;
    }

    public double OverlaySize { get => _overlaySize; set => SetProperty(ref _overlaySize, value); }
    public double OverlayOpacity { get => _overlayOpacity; set => SetProperty(ref _overlayOpacity, value); }
    public bool IsLocked { get => _isLocked; set => SetProperty(ref _isLocked, value); }
    public bool IsClickThrough { get => _isClickThrough; set => SetProperty(ref _isClickThrough, value); }
    public bool AlwaysOnTop { get => _alwaysOnTop; set => SetProperty(ref _alwaysOnTop, value); }
    public double Left { get => _left; set => SetProperty(ref _left, value); }
    public double Top { get => _top; set => SetProperty(ref _top, value); }

    /// <summary>The latest analysis snapshot for the renderer (may be null).</summary>
    public RadarSnapshot? GetSnapshot() => _engine.ReadSnapshot(_snapshot);

    /// <summary>Builds the center-panel state for the current frame.</summary>
    public RadarVisualState BuildVisualState()
    {
        var device = _capture.CurrentDevice;
        _state.ModeName = _engine.CurrentModeName;
        _state.DeviceName = device?.FriendlyName ?? "Brak urządzenia";
        _state.ChannelCount = device?.ChannelCount ?? 0;
        _state.SampleRate = device?.SampleRate ?? 0;
        _state.CaptureStatus = _capture.Status.Label();
        _state.ShowFps = _showFps;
        _state.ShowDebug = _showDebug;
        _state.ShowCenterInfo = _showCenterInfo;
        _state.Fps = _metrics.RenderFps;
        return _state;
    }

    /// <summary>Applies persisted settings to the observable overlay properties.</summary>
    public void ApplySettings(AppSettings settings)
    {
        OverlaySize = settings.RadarSize;
        OverlayOpacity = settings.Opacity;
        IsLocked = settings.Locked;
        IsClickThrough = settings.ClickThrough;
        AlwaysOnTop = settings.AlwaysOnTop;
        Left = settings.OverlayLeft;
        Top = settings.OverlayTop;
        _showFps = settings.ShowFps;
        _showDebug = settings.ShowDebug;
        _showCenterInfo = settings.ShowCenterInfo;
    }
}
