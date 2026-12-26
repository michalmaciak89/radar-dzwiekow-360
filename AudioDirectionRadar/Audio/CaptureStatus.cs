namespace AudioDirectionRadar.Audio;

/// <summary>Lifecycle state of the loopback capture, surfaced to the UI.</summary>
public enum CaptureStatus
{
    Stopped,
    Starting,
    Running,
    Error
}

public static class CaptureStatusLabels
{
    public static string Label(this CaptureStatus status) => status switch
    {
        CaptureStatus.Running => "Nasłuch aktywny",
        CaptureStatus.Starting => "Uruchamianie…",
        CaptureStatus.Error => "Błąd nasłuchu",
        _ => "Zatrzymano"
    };
}
