// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using AudioDirectionRadar.Settings;
using NAudio.CoreAudioApi;

namespace AudioDirectionRadar.Setup;

/// <summary>Jedna odwracalna zmiana urządzeń na czas nasłuchu, wspólna dla kreatora i automatyki.</summary>
internal sealed class AudioRouteSession(
    Func<DataFlow, EndpointDefaults> read, Func<EndpointDefaults, bool> write)
{
    private EndpointDefaults? _playback;
    private EndpointDefaults? _recording;
    private bool _manual;

    public bool Active => _playback is not null || _recording is not null;

    public void Start(string playback, string? microphone, bool manual)
    {
        if (Active)
            throw new InvalidOperationException("Najpierw przywróć poprzednie urządzenia.");
        _manual = manual;
        try
        {
            Switch(playback, DataFlow.Render, ref _playback);
            if (microphone is not null)
                Switch(microphone, DataFlow.Capture, ref _recording);
        }
        catch
        {
            Restore(new AppSettings(), rollback: true);
            throw;
        }
    }

    private void Switch(string id, DataFlow flow, ref EndpointDefaults? before)
    {
        var original = read(flow);
        if (original.Multimedia == id)
            return;
        if (original.Multimedia is null || original.Console is null || original.Communications is null)
            throw new InvalidOperationException("Nie można zapamiętać urządzeń Windows. Sprawdź ustawienia dźwięku.");
        // Rola komunikacji może być inna niż wyjście muzyki. Przed pierwszym
        // zapisem zapamiętaj cały zestaw także na wypadek częściowego błędu COM.
        before = original;
        if (!write(EndpointDefaults.All(id)))
            throw new InvalidOperationException("Windows nie przełączył wszystkich urządzeń. Sprawdź ustawienia dźwięku.");
    }

    public bool Restore(AppSettings settings, bool rollback = false)
    {
        string? playback = settings.OverridePlaybackRestore ? settings.RestoreDefaultDeviceId : null;
        string? recording = settings.OverrideRecordingRestore ? settings.RestoreRecordingDeviceId : null;
        if (_playback?.Restore(playback, rollback || _manual, write) == true)
            _playback = null;
        if (_recording?.Restore(recording, rollback || _manual, write) == true)
            _recording = null;
        return !Active;
    }
}
