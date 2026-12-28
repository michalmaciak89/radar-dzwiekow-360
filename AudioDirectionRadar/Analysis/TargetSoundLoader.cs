// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using Microsoft.Extensions.Logging;

namespace AudioDirectionRadar.Analysis;

/// <summary>Publishes only the fingerprint for the latest selection and capture rate.</summary>
internal sealed class TargetSoundLoader(ILogger logger, Func<string, int, TargetSoundDetector> load)
{
    private readonly object _sync = new();
    private int _sampleRate = 48000;
    private string? _path;
    private long _version;
    private volatile TargetSoundDetector? _current;
    private volatile string? _error;

    public TargetSoundDetector? Current => _current;
    public string? Error => _error;

    public Task SelectAsync(string path)
    {
        lock (_sync)
        {
            _path = path;
            return StartLoad();
        }
    }

    public Task SetSampleRateAsync(int rate)
    {
        lock (_sync)
        {
            if (rate == _sampleRate)
                return Task.CompletedTask;
            _sampleRate = rate;
            return StartLoad();
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _path = null;
            Invalidate();
        }
    }

    private void Invalidate()
    {
        _version++;
        _current?.Dispose();
        _current = null;
        _error = null;
    }

    // Called with _sync held. Decoding never holds the lock.
    private Task StartLoad()
    {
        Invalidate();
        if (_path is not string path)
            return Task.CompletedTask;
        int rate = _sampleRate;
        long version = _version;
        return Task.Run(() =>
        {
            try
            {
                var detector = load(path, rate);
                lock (_sync)
                {
                    if (_version != version)
                    {
                        detector.Dispose();
                        return;
                    }
                    _current = detector;
                }
                logger.LogInformation("Wczytano próbkę {Path} przy {Rate} Hz.", path, rate);
            }
            catch (Exception ex)
            {
                lock (_sync)
                {
                    if (_version != version)
                        return;
                    _error = ex switch
                    {
                        System.IO.FileNotFoundException => "Nie znaleziono pliku. Wybierz nagranie ponownie.",
                        System.IO.InvalidDataException => "Nagranie jest za krótkie lub za ciche. Wybierz dłuższą próbkę.",
                        _ => "Nie można odczytać pliku. Wybierz poprawny plik WAV lub MP3."
                    };
                }
                logger.LogError(ex, "Nie udało się wczytać próbki {Path}.", path);
            }
        });
    }
}
