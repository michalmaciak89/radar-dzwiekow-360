// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;

namespace AudioDirectionRadar.Settings;

/// <summary>
/// Loads and persists <see cref="AppSettings"/> as JSON under
/// <c>%AppData%\AudioDirectionRadar\settings.json</c> using
/// <see cref="System.Text.Json"/> (specification §3). Raises
/// <see cref="Changed"/> after a successful save so listeners (analysis, overlay)
/// can react without polling.
/// </summary>
public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ILogger<SettingsService> _logger;
    private readonly string _filePath;

    /// <summary>The live settings instance. Mutate, then call <see cref="Save"/>.</summary>
    public AppSettings Current { get; private set; } = new();

    /// <summary>Raised after settings are saved.</summary>
    public event EventHandler<AppSettings>? Changed;

    public SettingsService(ILogger<SettingsService> logger)
        : this(logger, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AudioDirectionRadar", "settings.json")) { }

    internal SettingsService(ILogger<SettingsService> logger, string filePath)
    {
        _logger = logger;
        _filePath = filePath;
    }

    /// <summary>Loads settings from disk, falling back to defaults on any error.</summary>
    public void Load()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                string json = File.ReadAllText(_filePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (loaded is not null)
                {
                    loaded.Normalize();
                    Current = loaded;
                    _logger.LogInformation("Wczytano ustawienia z pliku {Path}.", _filePath);
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Nie można odczytać ustawień. Użyto wartości domyślnych.");
        }
        Current = new AppSettings();
    }

    public string? SaveError { get; private set; }

    public bool Save() => Commit(Current);

    /// <summary>Podmienia plik i model dopiero po zapisaniu poprawnej kopii.</summary>
    public bool Commit(AppSettings next)
    {
        next.Normalize();
        string temp = _filePath + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            File.WriteAllText(temp, JsonSerializer.Serialize(next, JsonOptions));
            File.Move(temp, _filePath, overwrite: true);
        }
        catch (Exception ex)
        {
            SaveError = "Nie udało się zapisać ustawień. Sprawdź dostęp do folderu profilu.";
            _logger.LogError(ex, "Nie udało się zapisać ustawień.");
            return false;
        }

        SaveError = null;
        Current = next;
        Changed?.Invoke(this, Current);
        return true;
    }

    public void Reset() => Commit(new AppSettings());
}
