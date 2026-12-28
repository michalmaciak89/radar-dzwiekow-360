// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
using System.Runtime.InteropServices;
using AudioDirectionRadar.Audio;
using Microsoft.Extensions.Logging;
using NAudio.CoreAudioApi;

namespace AudioDirectionRadar.Setup;

internal sealed record EndpointDefaults(string? Console, string? Multimedia, string? Communications)
{
    public static EndpointDefaults All(string id) => new(id, id, id);

    public bool Restore(string? configured, bool rollback, Func<EndpointDefaults, bool> apply)
    {
        var preferred = configured is null ? null : All(configured);
        string? fallback = configured ?? Multimedia;
        var previous = new EndpointDefaults(Console ?? fallback, Multimedia ?? fallback, Communications ?? fallback);
        var first = rollback ? previous : preferred ?? previous;
        var second = rollback ? preferred : previous;
        return apply(first) || (second is not null && second != first && apply(second));
    }
}

/// <summary>
/// Detects 7.1-capable and VB-CABLE endpoints and automates the parts of the
/// configuration that have a usable API (setting the default endpoint), while
/// guiding the user to the Windows dialogs for the parts that do not (speaker
/// configuration, spatial sound). The application automates <i>configuration</i>,
/// never driver <i>installation</i> — that is a hard line (specification §7).
/// </summary>
public sealed class VirtualDeviceService : IDisposable
{
    /// <summary>Where to obtain the VB-CABLE driver (installed by the user).</summary>
    public const string VbCableDownloadUrl = "https://vb-audio.com/Cable/";

    private readonly ILogger<VirtualDeviceService> _logger;
    private readonly MMDeviceEnumerator _enumerator = new();

    public VirtualDeviceService(ILogger<VirtualDeviceService> logger)
    {
        _logger = logger;
    }

    /// <summary>True when the friendly name is a VB-Audio virtual cable endpoint.</summary>
    public static bool IsVirtualName(string friendlyName)
    {
        if (string.IsNullOrEmpty(friendlyName))
            return false;
        return friendlyName.Contains("VB-Audio", StringComparison.OrdinalIgnoreCase)
            || friendlyName.Contains("CABLE Input", StringComparison.OrdinalIgnoreCase)
            || friendlyName.Contains("CABLE Output", StringComparison.OrdinalIgnoreCase)
            || friendlyName.Contains("Voicemeeter", StringComparison.OrdinalIgnoreCase);
    }

    // Klasyfikacja wyjść do odsłuchu jest celowo szersza od identyfikacji kabla.
    internal static bool IsVbCable(string name) =>
        !name.Contains("Voicemeeter", StringComparison.OrdinalIgnoreCase) &&
        (name.Contains("VB-Audio Virtual Cable", StringComparison.OrdinalIgnoreCase) ||
         name.StartsWith("CABLE Input", StringComparison.OrdinalIgnoreCase) ||
         name.StartsWith("CABLE Output", StringComparison.OrdinalIgnoreCase));

    internal static AudioDeviceInfo? SelectCable(IEnumerable<AudioDeviceInfo> devices, string? id)
    {
        var candidates = devices.Where(d => IsVbCable(d.FriendlyName)).ToArray();
        if (!string.IsNullOrEmpty(id))
            return candidates.FirstOrDefault(d => d.Id == id);
        return candidates.Length == 1 ? candidates[0] : null;
    }

    public void Dispose() => _enumerator.Dispose();

    /// <summary>Resolves whether a device id refers to a virtual cable endpoint.</summary>
    public bool IsVirtualDevice(string deviceId)
    {
        try
        {
            using var device = _enumerator.GetDevice(deviceId);
            return IsVirtualName(device.FriendlyName);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Nie udało się rozpoznać urządzenia {Id}.", deviceId);
            return false;
        }
    }

    /// <summary>Returns the id of the current default render endpoint, or null.</summary>
    public string? GetDefaultRenderId() => GetDefaultId(DataFlow.Render, Role.Multimedia);

    /// <summary>Returns the id of the current default capture (recording) endpoint, or null.</summary>
    public string? GetDefaultCaptureId() => GetDefaultId(DataFlow.Capture, Role.Multimedia);

    internal EndpointDefaults GetDefaults(DataFlow flow) => new(
        GetDefaultId(flow, Role.Console), GetDefaultId(flow, Role.Multimedia),
        GetDefaultId(flow, Role.Communications));

    private string? GetDefaultId(DataFlow flow, Role role)
    {
        try
        {
            using var device = _enumerator.GetDefaultAudioEndpoint(flow, role);
            return device.ID;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Brak domyślnego urządzenia {Flow} dla roli {Role}.", flow, role);
            return null;
        }
    }

    public string? FindVbCableCaptureId()
    {
        string? match = null;
        foreach (var device in _enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
        {
            using (device)
            {
                if (!IsVbCable(device.FriendlyName))
                    continue;
                if (match is not null)
                    return null;
                match = device.ID;
            }
        }
        return match;
    }

    /// <summary>Lists real (non-virtual) capture endpoints — the candidates to restore as the default mic.</summary>
    public IReadOnlyList<AudioDeviceInfo> GetPhysicalCaptureDevices()
    {
        var list = new List<AudioDeviceInfo>();
        foreach (var device in _enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
        {
            using (device)
            {
                if (IsVirtualName(device.FriendlyName))
                    continue;
                int rate = 0, channels = 0, bits = 0;
                try
                {
                    var mix = device.AudioClient.MixFormat;
                    rate = mix.SampleRate;
                    channels = mix.Channels;
                    bits = mix.BitsPerSample;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Nie można odczytać parametrów mikrofonu {Id}.", device.ID);
                }
                list.Add(new AudioDeviceInfo(device.ID, device.FriendlyName, false, rate, channels, bits, "Miks", 0));
            }
        }
        return list;
    }

    internal bool TrySetDefaults(EndpointDefaults defaults)
    {
        IPolicyConfig? policyConfig = null;
        try
        {
            policyConfig = (IPolicyConfig)new PolicyConfigClient();
            bool SetRole(string? id, ERole role)
            {
                if (id is null)
                    return false;
                int result = policyConfig.SetDefaultEndpoint(id, role);
                if (result < 0)
                    _logger.LogWarning("Nie można ustawić {Device} dla roli {Role} (HRESULT {Result:X8}).", id, role, result);
                return result >= 0;
            }

            // A missing endpoint for one role must not prevent restoring the others.
            bool console = SetRole(defaults.Console, ERole.eConsole);
            bool multimedia = SetRole(defaults.Multimedia, ERole.eMultimedia);
            bool communications = SetRole(defaults.Communications, ERole.eCommunications);
            return console && multimedia && communications;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Nie udało się zmienić domyślnego urządzenia.");
            return false;
        }
        finally
        {
            if (policyConfig is not null)
                Marshal.ReleaseComObject(policyConfig);
        }
    }

    /// <summary>
    /// Opens the classic Sound control panel (Playback tab) so the user can run
    /// the speaker "Configure" wizard (set 7.1) — there is no public API to set a
    /// speaker configuration, so we take the user straight to it.
    /// </summary>
    public bool OpenSoundControlPanel()
    {
        return StartShell("rundll32.exe", "shell32.dll,Control_RunDLL mmsys.cpl,,0");
    }

    /// <summary>Opens Windows Settings → Sound, where spatial sound is configured.</summary>
    public bool OpenSpatialSoundSettings()
    {
        return StartShell("ms-settings:sound", null);
    }

    /// <summary>Opens the VB-CABLE download page in the default browser.</summary>
    public bool OpenVbCableDownloadPage()
    {
        return StartShell(VbCableDownloadUrl, null);
    }

    public bool OpenVolumeMixer() => StartShell("ms-settings:apps-volume", null);

    private bool StartShell(string fileName, string? arguments)
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = fileName,
                UseShellExecute = true
            };
            if (arguments is not null)
                psi.Arguments = arguments;
            using var process = System.Diagnostics.Process.Start(psi);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Nie udało się otworzyć {File}.", fileName);
            return false;
        }
    }

    // --- IPolicyConfig COM interop -----------------------------------------
    // Undocumented but well-known Core Audio policy interface used to change the
    // default endpoint. Only SetDefaultEndpoint is exercised; the earlier vtable
    // slots are declared as opaque placeholders purely to preserve slot ordering.

    private enum ERole
    {
        eConsole = 0,
        eMultimedia = 1,
        eCommunications = 2
    }

    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    private class PolicyConfigClient { }

    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"),
     InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat(IntPtr a, IntPtr b);
        [PreserveSig] int GetDeviceFormat(IntPtr a, int b, IntPtr c);
        [PreserveSig] int ResetDeviceFormat(IntPtr a);
        [PreserveSig] int SetDeviceFormat(IntPtr a, IntPtr b, IntPtr c);
        [PreserveSig] int GetProcessingPeriod(IntPtr a, int b, IntPtr c, IntPtr d);
        [PreserveSig] int SetProcessingPeriod(IntPtr a, IntPtr b);
        [PreserveSig] int GetShareMode(IntPtr a, IntPtr b);
        [PreserveSig] int SetShareMode(IntPtr a, IntPtr b);
        [PreserveSig] int GetPropertyValue(IntPtr a, int b, IntPtr c, IntPtr d);
        [PreserveSig] int SetPropertyValue(IntPtr a, int b, IntPtr c, IntPtr d);

        [PreserveSig]
        int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, ERole role);

        [PreserveSig] int SetEndpointVisibility(IntPtr a, int b);
    }
}
