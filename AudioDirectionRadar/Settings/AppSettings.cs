// SPDX-FileCopyrightText: 2026 Michał Maciak (pirAACi)
// SPDX-License-Identifier: GPL-3.0-only
namespace AudioDirectionRadar.Settings;

public enum SetupPrompt
{
    Offer,
    ResumeInstallation,
    Hidden
}

/// <summary>The monitoring path the user has chosen (specification §9).</summary>
public enum ListeningMode
{
    /// <summary>Radar only — the app never touches the audio path; zero added latency.</summary>
    RadarOnly,

    /// <summary>Binaural — render the virtual 7.1 to headphones via HRTF (adds latency).</summary>
    Binaural
}

/// <summary>
/// All persisted user settings, serialised to <c>%AppData%</c> as JSON
/// (specification §3, §10). Plain mutable POCO with sensible defaults so a fresh
/// install works without a settings file.
/// </summary>
public sealed class AppSettings
{
    // --- Audio ---
    public string? SelectedDeviceId { get; set; }

    // --- Radar ---
    public double RadarSize { get; set; } = 320;
    public double Opacity { get; set; } = 0.85;
    public float Sensitivity { get; set; } = 1.0f;
    public float SmoothingAttack { get; set; } = 0.6f;
    public float SmoothingRelease { get; set; } = 0.12f;
    public float NoiseGate { get; set; } = 0.0025f;
    public int BandLowHz { get; set; } = 150;
    public int BandHighHz { get; set; } = 2500;

    /// <summary>
    /// DRC contrast (gamma) applied to the radar intensity. Below 1 it lifts quiet
    /// sounds (footsteps) and compresses the top so loud sounds don't saturate the
    /// radar; 1.0 is linear (off). Lower = stronger.
    /// </summary>
    public float Contrast { get; set; } = 0.7f;

    /// <summary>Merge a balanced front-left/front-right pair into a single FRONT indicator.</summary>
    public bool CollapseFrontToCenter { get; set; } = true;

    /// <summary>
    /// Interpolate the radar direction between adjacent active speakers (vector-sum
    /// centroid) instead of snapping to each speaker's fixed angle. A sound sitting
    /// between two speakers then shows up between them; a clearly louder speaker
    /// pulls the marker onto itself. Surround/generic only — no effect on stereo.
    /// </summary>
    public bool InterpolateDirection { get; set; }

    // --- Overlay ---
    public bool AlwaysOnTop { get; set; } = true;
    public bool ClickThrough { get; set; }
    public bool Locked { get; set; }
    public bool ShowDebug { get; set; }
    public bool ShowFps { get; set; }

    /// <summary>Show the centre info text (device / mode / channels / status) on the radar.</summary>
    public bool ShowCenterInfo { get; set; } = true;
    public double OverlayLeft { get; set; } = 80;
    public double OverlayTop { get; set; } = 80;
    public bool OverlayVisible { get; set; } = true;

    // --- Target detection ---
    public string? TargetPath { get; set; }
    public float TargetThreshold { get; set; } = 0.62f;
    public bool TargetEnabled { get; set; }

    /// <summary>How long a detected target marker stays on the radar before fading, in seconds.</summary>
    public double TargetHoldSeconds { get; set; } = 2.0;

    /// <summary>Show only target markers, suppressing the ambient directional radar.</summary>
    public bool TargetOnlyMode { get; set; }

    // --- General ---
    public ListeningMode ListeningMode { get; set; } = ListeningMode.RadarOnly;

    /// <summary>Physical output device id for binaural monitoring (null = auto-pick a physical endpoint).</summary>
    public string? BinauralOutputDeviceId { get; set; }

    /// <summary>When true, set VB-CABLE as default while the radar runs and restore the real device on stop/exit.</summary>
    public bool AutoSwitchDefaultDevice { get; set; }

    // Starsze profile mogły automatycznie zapisać przypadkowe urządzenie.
    // Sam zapisany identyfikator nie stanowi zgody na nadpisanie ról Windows.
    public bool AutoSwitchMicrophone { get; set; }
    public bool OverridePlaybackRestore { get; set; }
    public bool OverrideRecordingRestore { get; set; }
    public string? CableDeviceId { get; set; }

    /// <summary>Remembered real default device to restore to after auto-switching (survives restarts).</summary>
    public string? RestoreDefaultDeviceId { get; set; }

    /// <summary>Recording (capture) device to restore as default after the radar stops (e.g. the real mic).</summary>
    public string? RestoreRecordingDeviceId { get; set; }
    public bool GameRulesWarningAccepted { get; set; }
    public SetupPrompt HeadphoneSetup { get; set; } = SetupPrompt.Offer;

    public void Normalize()
    {
        BandLowHz = Math.Clamp(BandLowHz, 20, 1000);
        BandHighHz = Math.Clamp(BandHighHz, BandLowHz + 50, 8000);
        RadarSize = Math.Clamp(RadarSize, 160, 900);
        Opacity = Math.Clamp(Opacity, 0.2, 1);
        TargetThreshold = Math.Clamp(TargetThreshold, 0.3f, 0.95f);
        TargetHoldSeconds = Math.Clamp(TargetHoldSeconds, 0.2, 6);
        if (string.IsNullOrWhiteSpace(TargetPath))
            TargetEnabled = false;
        if (!TargetEnabled)
            TargetOnlyMode = false;
        if (!AutoSwitchDefaultDevice)
            AutoSwitchMicrophone = false;
    }

    /// <summary>Projects the radar/analysis-relevant settings into analyzer parameters.</summary>
    public Analysis.AnalysisParameters ToAnalysisParameters() => new(
        Sensitivity: Sensitivity,
        NoiseGate: NoiseGate,
        SmoothingAttack: SmoothingAttack,
        SmoothingRelease: SmoothingRelease,
        BandLowHz: BandLowHz,
        BandHighHz: BandHighHz,
        NormalizationReference: 0.05f,
        CollapseSymmetricFront: CollapseFrontToCenter,
        InterpolateDirection: InterpolateDirection,
        Contrast: Contrast);

    /// <summary>Returns a shallow copy, used to hand a snapshot to the UI.</summary>
    public AppSettings Clone() => (AppSettings)MemberwiseClone();
}
