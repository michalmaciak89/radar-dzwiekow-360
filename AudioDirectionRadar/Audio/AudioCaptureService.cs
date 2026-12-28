// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace AudioDirectionRadar.Audio;

/// <summary>
/// Captures the system/game audio mix via WASAPI loopback on the <b>render
/// (playback) endpoint</b> of the current default device, de-interleaves it
/// without allocating on the audio thread, and raises <see cref="FrameAvailable"/>
/// synchronously so analyzers can run on the capture thread (specification §5).
///
/// <para>
/// Why loopback on the render side even for VB-CABLE (Topology B): the recording
/// pin of VB-CABLE will not open multi-channel through WASAPI on recent Windows,
/// but its render side configures as 7.1 like any speaker and loopback reads
/// exactly that. Do not "fix" this to use the capture pin — it is deliberate
/// (specification §2, Topology B).
/// </para>
/// </summary>
public sealed class AudioCaptureService : IAsyncDisposable
{
    // KSDATAFORMAT_SUBTYPE GUIDs used to interpret WAVEFORMATEXTENSIBLE streams.
    private static readonly Guid SubTypePcm =
        new("00000001-0000-0010-8000-00aa00389b71");
    private static readonly Guid SubTypeIeeeFloat =
        new("00000003-0000-0010-8000-00aa00389b71");

    private enum SampleType { Float32, Pcm16, Pcm24, Pcm32, Unsupported }

    private readonly ILogger<AudioCaptureService> _logger;
    private readonly AudioDeviceWatcher _watcher;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private MMDeviceEnumerator _enumerator = new();
    private WasapiLoopbackCapture? _capture;
    private MMDevice? _device;
    private AudioFrame? _frame;
    private SampleType _sampleType = SampleType.Unsupported;
    private int _bytesPerSample;
    private int _blockAlign;
    private volatile CaptureSession? _session;
    private volatile bool _disposed;
    private long _subscriberErrors;

    /// <summary>Raised on the capture thread with the freshly de-interleaved block.</summary>
    public event EventHandler<AudioFrame>? FrameAvailable;

    /// <summary>Raised when the capture lifecycle state changes.</summary>
    public event EventHandler<CaptureStatus>? StatusChanged;

    /// <summary>Raised when the active device (and its format/layout) changes.</summary>
    public event EventHandler<AudioDeviceInfo>? DeviceChanged;

    /// <summary>Raised on an unrecoverable capture error.</summary>
    public event EventHandler<Exception>? CaptureError;

    internal event EventHandler? RestartFailed;

    public CaptureStatus Status { get; private set; } = CaptureStatus.Stopped;
    public AudioDeviceInfo? CurrentDevice { get; private set; }
    public ChannelLayout? CurrentLayout { get; private set; }

    public AudioCaptureService(ILogger<AudioCaptureService> logger, AudioDeviceWatcher watcher)
    {
        _logger = logger;
        _watcher = watcher;
        _watcher.DefaultRenderDeviceChanged += OnDefaultDeviceChanged;
        _watcher.DeviceRemoved += OnDeviceRemoved;
        _watcher.Start();
    }

    /// <summary>
    /// Enumerates active render endpoints for selection in the UI. Returns plain
    /// DTOs so callers never hold COM objects.
    /// </summary>
    public IReadOnlyList<AudioDeviceInfo> GetRenderDevices()
    {
        var result = new List<AudioDeviceInfo>();
        string defaultId = string.Empty;
        try
        {
            using var def = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            defaultId = def.ID;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Brak domyślnego wyjścia audio.");
        }

        foreach (var device in _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            using (device)
            {
                try
                {
                    var mix = device.AudioClient.MixFormat;
                    result.Add(BuildDeviceInfo(device, mix, device.ID == defaultId));
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Nie można odczytać formatu urządzenia {Id}.", device.ID);
                }
            }
        }
        return result;
    }

    /// <summary>
    /// Starts loopback capture on the given device id, or the current default
    /// render endpoint when <paramref name="deviceId"/> is null. Safe to call
    /// while already running — it restarts cleanly.
    /// </summary>
    public async Task StartAsync(string? deviceId = null, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _session?.End();
            _session = new CaptureSession(deviceId);
            await StartInternalNoLockAsync(deviceId, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            EndSession();
            StopInternalNoLock();
            SetStatus(CaptureStatus.Error);
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Stops capture and releases the device. Idempotent.</summary>
    public async Task StopAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            EndSession();
            StopInternalNoLock();
            SetStatus(CaptureStatus.Stopped);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task StartInternalNoLockAsync(string? deviceId, CancellationToken cancellationToken)
    {
        StopInternalNoLock();
        SetStatus(CaptureStatus.Starting);

        // Opening the WASAPI client touches COM; do it off the calling thread so
        // a UI-thread caller never blocks on device negotiation.
        await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var device = _device = ResolveDevice(deviceId);
            var capture = _capture = new WasapiLoopbackCapture(device);
            WaveFormat format = capture.WaveFormat;

            var layout = ChannelMapper.BuildLayout(format);
            var info = BuildDeviceInfo(device, format, IsDefaultDevice(device));

            _sampleType = DetermineSampleType(format);
            if (_sampleType == SampleType.Unsupported)
                throw new NotSupportedException(
                    $"Nieobsługiwany format dźwięku {format.Encoding} {format.BitsPerSample}-bit.");
            _bytesPerSample = format.BitsPerSample / 8;
            _blockAlign = format.BlockAlign;

            // Pre-size the de-interleave buffers to ~120 ms so the audio callback
            // never reallocates once running.
            int capacity = Math.Max(format.SampleRate / 8, 4096);
            var frame = new AudioFrame(format.Channels, capacity, format.SampleRate, layout);

            capture.DataAvailable += OnDataAvailable;
            capture.RecordingStopped += OnRecordingStopped;

            _frame = frame;
            CurrentDevice = info;
            CurrentLayout = layout;

            // Monitoring must stop a conflicting route before the first loopback frame.
            DeviceChanged?.Invoke(this, info);
            capture.StartRecording();

            _logger.LogInformation(
                "Rozpoczęto nasłuch na urządzeniu {Name} ({Channels} kan., {Rate} Hz, maska 0x{Mask:X}).",
                info.FriendlyName, info.ChannelCount, info.SampleRate, info.ChannelMask);
        }, cancellationToken).ConfigureAwait(false);

        SetStatus(CaptureStatus.Running);
    }

    private void StopInternalNoLock()
    {
        if (_capture is not null)
        {
            _capture.DataAvailable -= OnDataAvailable;
            _capture.RecordingStopped -= OnRecordingStopped;
            try { _capture.StopRecording(); }
            catch (Exception ex) { _logger.LogDebug(ex, "Błąd zatrzymania nasłuchu."); }
            _capture.Dispose();
            _capture = null;
        }
        _device?.Dispose();
        _device = null;
        _frame = null;
        CurrentDevice = null;
        CurrentLayout = null;
    }

    private MMDevice ResolveDevice(string? deviceId)
    {
        if (!string.IsNullOrEmpty(deviceId))
        {
            // Przypięte źródło nie może po cichu przełączyć się na inne urządzenie.
            return _enumerator.GetDevice(deviceId);
        }
        return _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
    }

    private bool IsDefaultDevice(MMDevice device)
    {
        try
        {
            using var def = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            return def.ID == device.ID;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// The audio callback. Runs on NAudio's capture thread. Strictly allocation
    /// free: it only fills the pre-allocated <see cref="AudioFrame"/> and raises
    /// the synchronous event. No <c>new</c>, no LINQ, no strings (specification §5).
    /// </summary>
    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        var frame = _frame;
        if (frame is null || e.BytesRecorded <= 0)
            return;

        int channels = frame.ChannelCount;
        int frames = e.BytesRecorded / _blockAlign;
        if (frames <= 0)
            return;

        // Defensive: if a driver hands us a larger block than our pre-size, grow
        // once. This is off the steady-state hot path.
        if (frames > frame.Capacity)
            frame.EnsureCapacity(channels, frames, frame.SampleRate, frame.Layout);

        Deinterleave(e.Buffer, frames, channels, frame);
        frame.SetFrameCount(frames);

        // A faulty subscriber must never tear down the capture. If a handler
        // throws on the capture thread, NAudio would stop recording with that
        // exception and trigger an endless stop/error/restart loop — so we
        // isolate subscriber exceptions here and keep capturing.
        try
        {
            FrameAvailable?.Invoke(this, frame);
        }
        catch (Exception ex)
        {
            if (_subscriberErrors++ % 200 == 0)
                _logger.LogError(ex, "Błąd przetwarzania bloku ({Count}). Nasłuch trwa.", _subscriberErrors);
        }
    }

    private void Deinterleave(byte[] buffer, int frames, int channels, AudioFrame frame)
    {
        var span = buffer.AsSpan();
        int bps = _bytesPerSample;
        int block = _blockAlign;

        switch (_sampleType)
        {
            case SampleType.Float32:
                for (int c = 0; c < channels; c++)
                {
                    var dst = frame.Channel(c);
                    int baseOffset = c * bps;
                    for (int f = 0; f < frames; f++)
                        dst[f] = MemoryMarshal.Read<float>(span.Slice(f * block + baseOffset, 4));
                }
                break;

            case SampleType.Pcm16:
                for (int c = 0; c < channels; c++)
                {
                    var dst = frame.Channel(c);
                    int baseOffset = c * bps;
                    for (int f = 0; f < frames; f++)
                    {
                        short s = MemoryMarshal.Read<short>(span.Slice(f * block + baseOffset, 2));
                        dst[f] = s / 32768f;
                    }
                }
                break;

            case SampleType.Pcm24:
                for (int c = 0; c < channels; c++)
                {
                    var dst = frame.Channel(c);
                    int baseOffset = c * bps;
                    for (int f = 0; f < frames; f++)
                    {
                        int o = f * block + baseOffset;
                        int sample = (span[o] << 8) | (span[o + 1] << 16) | (span[o + 2] << 24);
                        dst[f] = (sample >> 8) / 8388608f;
                    }
                }
                break;

            case SampleType.Pcm32:
                for (int c = 0; c < channels; c++)
                {
                    var dst = frame.Channel(c);
                    int baseOffset = c * bps;
                    for (int f = 0; f < frames; f++)
                    {
                        int s = MemoryMarshal.Read<int>(span.Slice(f * block + baseOffset, 4));
                        dst[f] = s / 2147483648f;
                    }
                }
                break;
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        var session = _session;
        if (e.Exception is not null && session is not null && ReferenceEquals(sender, _capture))
        {
            _logger.LogError(e.Exception, "Nieoczekiwane zatrzymanie nasłuchu.");
            SetStatus(CaptureStatus.Error);
            CaptureError?.Invoke(this, e.Exception);

            // A device that vanished mid-stream surfaces here too; attempt a
            // hot-swap to whatever the new default is.
            _ = TryHotSwapAsync(session);
        }
    }

    private void OnDefaultDeviceChanged(object? sender, string newDefaultId)
    {
        // Only follow the system default when the user has not pinned a device.
        var session = _session;
        if (session is not null && string.IsNullOrEmpty(session.DeviceId) &&
            !string.Equals(newDefaultId, CurrentDevice?.Id, StringComparison.OrdinalIgnoreCase))
            _ = TryHotSwapAsync(session);
    }

    private void OnDeviceRemoved(object? sender, string removedId)
    {
        var session = _session;
        if (session is not null && string.Equals(CurrentDevice?.Id, removedId, StringComparison.OrdinalIgnoreCase))
            _ = TryHotSwapAsync(session);
    }

    /// <summary>
    /// Re-resolves and restarts capture after a device change. Coalesces bursts
    /// of notifications (Windows fires several per default-device switch) so we
    /// restart exactly once.
    /// </summary>
    private Task TryHotSwapAsync(CaptureSession session) =>
        session.RestartAfterAsync(TimeSpan.FromMilliseconds(250), _gate, () => RestartAfterDeviceChangeAsync(session.DeviceId));

    private async Task RestartAfterDeviceChangeAsync(string? deviceId)
    {
        if (_disposed)
            return;
        try
        {
            await StartInternalNoLockAsync(deviceId, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            EndSession();
            StopInternalNoLock();
            _logger.LogError(ex, "Nie udało się ponownie otworzyć źródła dźwięku.");
            SetStatus(CaptureStatus.Error);
            CaptureError?.Invoke(this, ex);
            RestartFailed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void EndSession()
    {
        _session?.End();
        _session = null;
    }

    private static SampleType DetermineSampleType(WaveFormat format)
    {
        switch (format.Encoding)
        {
            case WaveFormatEncoding.IeeeFloat when format.BitsPerSample == 32:
                return SampleType.Float32;
            case WaveFormatEncoding.Pcm:
                return format.BitsPerSample switch
                {
                    16 => SampleType.Pcm16,
                    24 => SampleType.Pcm24,
                    32 => SampleType.Pcm32,
                    _ => SampleType.Unsupported
                };
            case WaveFormatEncoding.Extensible when format is WaveFormatExtensible ext:
                if (ext.SubFormat == SubTypeIeeeFloat && format.BitsPerSample == 32)
                    return SampleType.Float32;
                if (ext.SubFormat == SubTypePcm)
                    return format.BitsPerSample switch
                    {
                        16 => SampleType.Pcm16,
                        24 => SampleType.Pcm24,
                        32 => SampleType.Pcm32,
                        _ => SampleType.Unsupported
                    };
                return SampleType.Unsupported;
            default:
                return SampleType.Unsupported;
        }
    }

    private static AudioDeviceInfo BuildDeviceInfo(MMDevice device, WaveFormat format, bool isDefault)
    {
        int mask = ChannelMapper.BuildLayout(format).ChannelMask;
        string sampleFormat = format.Encoding switch
        {
            WaveFormatEncoding.IeeeFloat => "zmiennoprzecinkowy",
            WaveFormatEncoding.Pcm => "PCM",
            WaveFormatEncoding.Extensible when format is WaveFormatExtensible ext =>
                ext.SubFormat == SubTypeIeeeFloat ? "zmiennoprzecinkowy" : "PCM (rozszerzony)",
            _ => format.Encoding.ToString()
        };

        return new AudioDeviceInfo(
            device.ID,
            device.FriendlyName,
            isDefault,
            format.SampleRate,
            format.Channels,
            format.BitsPerSample,
            sampleFormat,
            mask);
    }

    private void SetStatus(CaptureStatus status)
    {
        if (Status == status)
            return;
        Status = status;
        StatusChanged?.Invoke(this, status);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;
        _disposed = true;

        _watcher.DefaultRenderDeviceChanged -= OnDefaultDeviceChanged;
        _watcher.DeviceRemoved -= OnDeviceRemoved;

        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            EndSession();
            StopInternalNoLock();
        }
        finally
        {
            _gate.Release();
        }

        // Delayed endpoint callbacks can still enter the gate to observe disposal.
        _enumerator.Dispose();
    }
}
