// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using Microsoft.Extensions.Logging;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace AudioDirectionRadar.Audio;

/// <summary>
/// Watches the system for audio endpoint changes using the Core Audio
/// <see cref="IMMNotificationClient"/> callback interface — event-driven, never
/// polling (specification §11). Raises <see cref="DefaultRenderDeviceChanged"/>
/// when the default render device changes and <see cref="DeviceRemoved"/> when a
/// device disappears, so <see cref="AudioCaptureService"/> can hot-swap.
/// </summary>
public sealed class AudioDeviceWatcher : IMMNotificationClient, IDisposable
{
    private readonly ILogger<AudioDeviceWatcher> _logger;
    private readonly MMDeviceEnumerator _enumerator;
    private bool _registered;
    private bool _disposed;

    /// <summary>Raised when the default render (playback) endpoint changes.</summary>
    public event EventHandler<string>? DefaultRenderDeviceChanged;

    /// <summary>Raised when an endpoint is removed or disabled.</summary>
    public event EventHandler<string>? DeviceRemoved;

    public AudioDeviceWatcher(ILogger<AudioDeviceWatcher> logger)
    {
        _logger = logger;
        _enumerator = new MMDeviceEnumerator();
    }

    /// <summary>Starts receiving endpoint notifications. Idempotent.</summary>
    public void Start()
    {
        if (_registered || _disposed)
            return;
        _enumerator.RegisterEndpointNotificationCallback(this);
        _registered = true;
        _logger.LogInformation("Rozpoczęto śledzenie urządzeń audio.");
    }

    void IMMNotificationClient.OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
    {
        // We only care about the multimedia render endpoint — that is what
        // loopback follows. Console/communications roles are ignored to avoid
        // double-firing on a single user action.
        if (flow == DataFlow.Render && role == Role.Multimedia)
        {
            _logger.LogInformation("Zmieniono wyjście domyślne na {DeviceId}.", defaultDeviceId);
            DefaultRenderDeviceChanged?.Invoke(this, defaultDeviceId);
        }
    }

    void IMMNotificationClient.OnDeviceStateChanged(string deviceId, DeviceState newState)
    {
        if (newState != DeviceState.Active)
        {
            _logger.LogInformation("Urządzenie {DeviceId} zmieniło stan na {State}.", deviceId, newState);
            DeviceRemoved?.Invoke(this, deviceId);
        }
    }

    void IMMNotificationClient.OnDeviceRemoved(string deviceId)
    {
        _logger.LogInformation("Usunięto urządzenie {DeviceId}.", deviceId);
        DeviceRemoved?.Invoke(this, deviceId);
    }

    void IMMNotificationClient.OnDeviceAdded(string pwstrDeviceId)
    {
        // No action required; the capture service re-resolves the default device
        // on demand. Logged for diagnostics only.
        _logger.LogDebug("Dodano urządzenie {DeviceId}.", pwstrDeviceId);
    }

    void IMMNotificationClient.OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key)
    {
        // Property churn (volume, format negotiation) is noisy and not actionable
        // for our purposes.
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        if (_registered)
        {
            try
            {
                _enumerator.UnregisterEndpointNotificationCallback(this);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Nie udało się zakończyć śledzenia urządzeń.");
            }
            _registered = false;
        }
        _enumerator.Dispose();
    }
}
