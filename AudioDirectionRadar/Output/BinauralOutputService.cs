// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using AudioDirectionRadar.Audio;
using AudioDirectionRadar.Setup;
using Microsoft.Extensions.Logging;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace AudioDirectionRadar.Output;

/// <summary>
/// Opcjonalny odsłuch binauralny na fizycznym wyjściu słuchawkowym.
/// Żądany czas bufora nie jest pomiarem opóźnienia całego toru.
/// </summary>
public sealed class BinauralOutputService : IDisposable
{
    private const int RequestedLatencyMs = 50;
    private sealed class OutputSelectionException(string message) : InvalidOperationException(message);

    private readonly ILogger<BinauralOutputService> _logger;
    private readonly AudioCaptureService _capture;
    private readonly MMDeviceEnumerator _enumerator = new();
    private readonly object _sync = new();

    private WasapiOut? _output;
    private MMDevice? _outputDevice;
    private string? _outputDeviceId;
    private BufferedWaveProvider? _buffer;
    private BinauralRenderer? _renderer;
    private float[] _stereoScratch = new float[8192];
    private byte[] _byteScratch = new byte[8192 * 4];
    private int _streamRate;
    private int _builtChannels = -1;
    private int _builtMask = -1;
    private volatile bool _active;
    private long _renderErrors;
    private long _framesPushed;

    public BinauralOutputService(ILogger<BinauralOutputService> logger, AudioCaptureService capture)
    {
        _logger = logger;
        _capture = capture;
        _capture.DeviceChanged += OnCaptureDeviceChanged;
    }

    public bool IsActive => _active;

    /// <summary>Friendly name of the device binaural is currently playing to, if active.</summary>
    public string? ActiveOutputName { get; private set; }

    /// <summary>Reason the last start attempt failed, for display in the UI.</summary>
    public string? LastError { get; private set; }

    /// <summary>Audio blocks rendered and pushed to the output buffer this session.</summary>
    public long FramesPushed => Interlocked.Read(ref _framesPushed);

    /// <summary>Count of render/playback errors this session.</summary>
    public long RenderErrors => Interlocked.Read(ref _renderErrors);

    /// <summary>Current depth of the output buffer in milliseconds.</summary>
    public double BufferedMs => _buffer?.BufferedDuration.TotalMilliseconds ?? 0;

    /// <summary>Żądany bufor wyjścia WASAPI. Rzeczywiste opóźnienie zależy od sterownika.</summary>
    public double OutputBufferMs => RequestedLatencyMs;

    /// <summary>
    /// Lists real (non-virtual) render endpoints suitable as the headphone output,
    /// excluding VB-CABLE so the user does not route audio back into the cable.
    /// </summary>
    public IReadOnlyList<AudioDeviceInfo> GetPhysicalOutputDevices()
    {
        var list = new List<AudioDeviceInfo>();
        foreach (var device in _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            using (device)
            {
                if (VirtualDeviceService.IsVirtualName(device.FriendlyName))
                    continue;
                try
                {
                    var mix = device.AudioClient.MixFormat;
                    list.Add(new AudioDeviceInfo(device.ID, device.FriendlyName, false,
                        mix.SampleRate, mix.Channels, mix.BitsPerSample, "Miks", 0));
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Nie można odczytać wyjścia {Id}.", device.ID);
                }
            }
        }
        return list;
    }

    /// <summary>
    /// Starts binaural playback on the selected device or another physical
    /// output distinct from capture. Capture must already be running so the stream format is
    /// known. Returns false (and logs) if the output could not be opened.
    /// </summary>
    public bool Start(string? outputDeviceId)
    {
        lock (_sync)
        {
            StopNoLock();

            var captureDevice = _capture.CurrentDevice;
            if (captureDevice is null || _capture.Status != CaptureStatus.Running)
            {
                LastError = "Najpierw uruchom przechwytywanie dźwięku.";
                _logger.LogWarning("Próba włączenia odsłuchu przed rozpoczęciem nasłuchu.");
                return false;
            }

            try
            {
                var outputDevice = _outputDevice = ResolveOutputDevice(outputDeviceId, captureDevice.Id);
                _outputDeviceId = outputDevice.ID;
                if (GetOutputConflict(captureDevice.Id, _outputDeviceId, outputDevice.FriendlyName) is string conflict)
                    throw new OutputSelectionException(conflict);

                int mixRate = outputDevice.AudioClient.MixFormat.SampleRate;
                _streamRate = captureDevice.SampleRate;

                _buffer = new BufferedWaveProvider(
                    WaveFormat.CreateIeeeFloatWaveFormat(_streamRate, 2))
                {
                    BufferDuration = TimeSpan.FromMilliseconds(500),
                    DiscardOnBufferOverflow = true
                };

                ISampleProvider sampleProvider = _buffer.ToSampleProvider();
                if (mixRate != _streamRate)
                    sampleProvider = new WdlResamplingSampleProvider(sampleProvider, mixRate);
                IWaveProvider waveProvider = sampleProvider.ToWaveProvider();

                _output = InitOutput(outputDevice, waveProvider);
                _output.PlaybackStopped += OnPlaybackStopped;
                _output.Play();

                _builtChannels = -1; // force renderer rebuild on first frame
                _builtMask = -1;
                _active = true;
                ActiveOutputName = outputDevice.FriendlyName;
                LastError = null;
                _capture.FrameAvailable += OnFrameAvailable;

                _logger.LogInformation(
                    "Włączono odsłuch na urządzeniu {Name} (żądany bufor {Latency} ms).",
                    outputDevice.FriendlyName, RequestedLatencyMs);
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex is OutputSelectionException ? ex.Message : "Nie można uruchomić odsłuchu. Sprawdź wyjście słuchawkowe.";
                _logger.LogError(ex, "Nie można uruchomić odsłuchu.");
                StopNoLock();
                return false;
            }
        }
    }

    /// <summary>Stops binaural playback and releases the output device.</summary>
    public void Stop()
    {
        lock (_sync)
        {
            StopNoLock();
            LastError = null;
        }
    }

    /// <summary>
    /// Resolves the binaural output endpoint. With an explicit id, uses it. With
    /// none, prefers a real (non-virtual) endpoint so audio reaches physical
    /// headphones rather than playing back into VB-CABLE — which is the system
    /// default in Topology B. Automatic selection also excludes the capture endpoint.
    /// </summary>
    private MMDevice ResolveOutputDevice(string? deviceId, string captureId)
    {
        if (!string.IsNullOrEmpty(deviceId))
            return _enumerator.GetDevice(deviceId);

        MMDevice? chosen = null;
        foreach (var device in _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
        {
            if (chosen is null && GetOutputConflict(captureId, device.ID, device.FriendlyName) is null)
                chosen = device; // keep the first physical endpoint
            else
                device.Dispose();
        }
        return chosen ?? throw new OutputSelectionException("Brak osobnego fizycznego wyjścia do odsłuchu. Wybierz tryb samego radaru.");
    }

    private const string LoopbackConflictMessage =
        "Radar przechwytuje dźwięk z tego wyjścia. Wybierz inne urządzenie do odsłuchu.";

    internal static string? GetOutputConflict(string captureId, string outputId, string outputName)
    {
        if (string.Equals(captureId, outputId, StringComparison.OrdinalIgnoreCase))
            return LoopbackConflictMessage;
        if (VirtualDeviceService.IsVirtualName(outputName))
            return $"Wybierz fizyczne wyjście zamiast {outputName}.";
        return null;
    }

    private void OnCaptureDeviceChanged(object? sender, AudioDeviceInfo device)
    {
        lock (_sync)
        {
            if (!_active)
                return;
            if (string.Equals(_outputDeviceId, device.Id, StringComparison.OrdinalIgnoreCase))
                LastError = LoopbackConflictMessage;
            else if (device.SampleRate != _streamRate)
                LastError = "Zmieniono częstotliwość próbkowania. Włącz odsłuch ponownie.";
            else
                return;

            _logger.LogInformation("Zatrzymanie odsłuchu. {Reason}", LastError);
            StopNoLock();
        }
    }

    /// <summary>
    /// Initialises a shared-mode WasapiOut. Uses <b>push (timer-driven) mode</b>,
    /// not event-sync: many drivers — Bluetooth headsets especially — accept an
    /// event-sync Init without error yet never pull data, producing silence with
    /// no exception. Push mode drives the render client from a timer and is far
    /// more compatible. Event-sync is only tried as a last resort.
    /// </summary>
    private WasapiOut InitOutput(MMDevice device, IWaveProvider provider)
    {
        WasapiOut Open(bool eventSync)
        {
            var output = new WasapiOut(device, AudioClientShareMode.Shared, eventSync, RequestedLatencyMs);
            try
            {
                output.Init(provider);
                return output;
            }
            catch
            {
                output.Dispose();
                throw;
            }
        }
        try { return Open(false); }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Błąd uruchomienia wyjścia WASAPI. Ponowna próba w trybie zdarzeń.");
            return Open(true);
        }
    }

    private void TryWriteErrorFile(Exception ex)
    {
        try
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AudioDirectionRadar");
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, "binaural.log"), $"{DateTime.Now:o}\n{ex}\n\n");
        }
        catch { /* best effort */ }
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        // Wywołanie może nadejść z wątku WASAPI. Zwalnianie na nim odtwarzacza
        // mogłoby czekać na zakończenie tego samego wątku.
        _ = Task.Run(() =>
        {
            lock (_sync)
            {
                if (!_active || !ReferenceEquals(sender, _output)) return;
                LastError = "Odsłuch został przerwany. Sprawdź wyjście słuchawkowe.";
                StopNoLock();
            }
        });
    }

    private void StopNoLock()
    {
        if (_active)
            _capture.FrameAvailable -= OnFrameAvailable;
        _active = false;
        ActiveOutputName = null;
        Interlocked.Exchange(ref _framesPushed, 0);
        Interlocked.Exchange(ref _renderErrors, 0);

        if (_output != null) _output.PlaybackStopped -= OnPlaybackStopped;
        try { _output?.Stop(); }
        catch (Exception ex) { _logger.LogDebug(ex, "Błąd zatrzymania wyjścia WASAPI."); }
        _output?.Dispose();
        _output = null;
        _outputDevice?.Dispose();
        _outputDevice = null;
        _outputDeviceId = null;
        _buffer = null;
        _renderer = null;
    }

    private void OnFrameAvailable(object? sender, AudioFrame frame)
    {
        // This runs on the capture thread. It must never throw out of here, or it
        // would tear down the loopback capture and cause a stop/error/restart loop.
        try
        {
            EnsureRenderer(frame);
            var renderer = _renderer;
            var buffer = _buffer;
            if (renderer is null || buffer is null)
                return;

            int needed = frame.FrameCount * 2;
            if (_stereoScratch.Length < needed)
            {
                _stereoScratch = new float[needed];
                _byteScratch = new byte[needed * 4];
            }

            int frames = renderer.Render(frame, _stereoScratch);
            int floats = frames * 2;
            Buffer.BlockCopy(_stereoScratch, 0, _byteScratch, 0, floats * sizeof(float));
            buffer.AddSamples(_byteScratch, 0, floats * sizeof(float));
            Interlocked.Increment(ref _framesPushed);
        }
        catch (Exception ex)
        {
            long n = Interlocked.Increment(ref _renderErrors);
            if (n == 1)
                TryWriteErrorFile(ex);
            if (n % 200 == 1)
                _logger.LogError(ex, "Błąd przetwarzania lub odtwarzania dźwięku ({Count}).", n);
        }
    }

    private void EnsureRenderer(AudioFrame frame)
    {
        var layout = frame.Layout;
        if (frame.ChannelCount == _builtChannels && layout.ChannelMask == _builtMask)
            return;
        _renderer = new BinauralRenderer(layout, frame.SampleRate);
        _builtChannels = frame.ChannelCount;
        _builtMask = layout.ChannelMask;
    }

    public void Dispose()
    {
        _capture.DeviceChanged -= OnCaptureDeviceChanged;
        Stop();
        _enumerator.Dispose();
    }
}
