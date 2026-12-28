// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AudioDirectionRadar.Settings;
using SkiaSharp;

namespace AudioDirectionRadar.Overlay;

/// <summary>
/// The radar overlay: a transparent, always-on-top, optionally click-through
/// window that draws the Skia radar into a <see cref="WriteableBitmap"/> on the
/// CPU at the display refresh rate (specification §10). Draggable and resizable
/// when unlocked; persists position/size to settings on close.
/// </summary>
public partial class RadarOverlayWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x20;
    private const int WsExLayered = 0x80000;

    private readonly RadarViewModel _viewModel;
    private readonly RadarRenderer _renderer;
    private readonly SettingsService _settings;
    private readonly Diagnostics.DebugMetrics _metrics;

    private WriteableBitmap? _bitmap;
    private int _pixelWidth;
    private int _pixelHeight;
    private long _lastFrameTimestamp;
    private double _fps;
    private IntPtr _hwnd;
    private bool _renderingHooked;

    public RadarOverlayWindow(
        RadarViewModel viewModel,
        RadarRenderer renderer,
        SettingsService settings,
        Diagnostics.DebugMetrics metrics)
    {
        _viewModel = viewModel;
        _renderer = renderer;
        _settings = settings;
        _metrics = metrics;

        DataContext = viewModel;
        InitializeComponent();

        Loaded += OnLoaded;
        Closing += OnClosing;
        ResizeThumb.DragCompleted += (_, _) => SaveGeometry();
        IsVisibleChanged += (_, _) => SetRendering(IsLoaded && IsVisible);
        SizeChanged += (_, _) => EnsureBitmap();
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        ApplyClickThrough(_viewModel.IsClickThrough);
        UpdateLockState();
        EnsureBitmap();

        SetRendering(IsVisible);
    }

    private void SetRendering(bool enabled)
    {
        if (_renderingHooked == enabled)
            return;
        _renderingHooked = enabled;
        _fps = 0;
        if (enabled)
        {
            _lastFrameTimestamp = Stopwatch.GetTimestamp();
            CompositionTarget.Rendering += OnRendering;
        }
        else
        {
            CompositionTarget.Rendering -= OnRendering;
            _metrics.RecordRenderFps(0);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(RadarViewModel.IsClickThrough):
                ApplyClickThrough(_viewModel.IsClickThrough);
                break;
            case nameof(RadarViewModel.IsLocked):
                UpdateLockState();
                break;
            case nameof(RadarViewModel.OverlaySize):
                EnsureBitmap();
                break;
        }
    }

    private void UpdateLockState()
    {
        // The resize grip is meaningless while locked; hide it so the overlay is
        // truly static.
        ResizeThumb.Visibility = _viewModel.IsLocked ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// Recreates the back buffer to match the overlay's device-pixel size so the
    /// radar stays crisp on high-DPI displays.
    /// </summary>
    private void EnsureBitmap()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0)
            return;

        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        int pw = Math.Max(1, (int)Math.Round(ActualWidth * dpi.DpiScaleX));
        int ph = Math.Max(1, (int)Math.Round(ActualHeight * dpi.DpiScaleY));
        if (pw == _pixelWidth && ph == _pixelHeight && _bitmap is not null)
            return;

        _pixelWidth = pw;
        _pixelHeight = ph;
        _bitmap = new WriteableBitmap(pw, ph, 96 * dpi.DpiScaleX, 96 * dpi.DpiScaleY,
            PixelFormats.Pbgra32, null);
        RadarImage.Source = _bitmap;
    }

    /// <summary>
    /// The render loop. CompositionTarget.Rendering fires once per WPF composition
    /// pass (display refresh). We render the radar with Skia straight into the
    /// bitmap's back buffer — no intermediate allocations.
    /// </summary>
    private void OnRendering(object? sender, EventArgs e)
    {
        if (_bitmap is null)
            return;

        long now = Stopwatch.GetTimestamp();
        double dt = (now - _lastFrameTimestamp) / (double)Stopwatch.Frequency;
        if (dt > 0)
        {
            // Exponentially-smoothed FPS for a steady on-screen readout.
            double instant = 1.0 / dt;
            _fps = _fps <= 0 ? instant : _fps * 0.9 + instant * 0.1;
            _metrics.RecordRenderFps(_fps);
        }
        _lastFrameTimestamp = now;

        var snapshot = _viewModel.GetSnapshot();
        var state = _viewModel.BuildVisualState();

        _bitmap.Lock();
        try
        {
            var info = new SKImageInfo(_pixelWidth, _pixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul);
            using var surface = SKSurface.Create(info, _bitmap.BackBuffer, _bitmap.BackBufferStride);
            _renderer.Render(surface.Canvas, _pixelWidth, _pixelHeight, snapshot, state);
            surface.Canvas.Flush();
            _bitmap.AddDirtyRect(new Int32Rect(0, 0, _pixelWidth, _pixelHeight));
        }
        finally
        {
            _bitmap.Unlock();
        }
    }

    private void OnWindowMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Drag to reposition only when unlocked (and not click-through, in which
        // case mouse events do not reach us at all).
        if (!_viewModel.IsLocked && e.ButtonState == MouseButtonState.Pressed)
        {
            try { DragMove(); SaveGeometry(); }
            catch (InvalidOperationException) { /* race with mouse-up; ignore */ }
        }
    }

    private void OnResizeThumbDragDelta(object sender, DragDeltaEventArgs e)
    {
        if (_viewModel.IsLocked)
            return;
        double delta = (e.HorizontalChange + e.VerticalChange) / 2.0;
        double newSize = Math.Clamp(_viewModel.OverlaySize + delta, 160, 900);
        _viewModel.OverlaySize = newSize;
    }

    private void ApplyClickThrough(bool enabled)
    {
        if (_hwnd == IntPtr.Zero)
            return;

        int style = GetWindowLong(_hwnd, GwlExStyle);
        if (enabled)
            style |= WsExTransparent | WsExLayered;
        else
            style &= ~WsExTransparent;
        SetWindowLong(_hwnd, GwlExStyle, style);
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        SetRendering(false);

        SaveGeometry();
    }

    internal void SaveGeometry()
    {
        if (!IsLoaded || !double.IsFinite(Left) || !double.IsFinite(Top))
            return;
        _settings.Current.OverlayLeft = Left;
        _settings.Current.OverlayTop = Top;
        _settings.Current.RadarSize = _viewModel.OverlaySize;
        _settings.Save();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}
