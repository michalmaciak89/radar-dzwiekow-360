using System.Windows;
using AudioDirectionRadar.UI;

namespace AudioDirectionRadar.Setup;

/// <summary>Kreator korzysta z tej samej sesji i tego samego pomiaru co panel główny.</summary>
public partial class SetupWizardWindow : Window
{
    private readonly VirtualDeviceService _devices;
    private readonly MainViewModel _panel;

    public SetupWizardWindow(VirtualDeviceService devices, MainViewModel panel)
    {
        _devices = devices;
        _panel = panel;
        InitializeComponent();
        DataContext = panel;
        ShowDetection();
    }

    private void ShowDetection()
    {
        string format = _panel.Devices.Any(d => d.ChannelCount == 8)
            ? "Znaleziono wyjście 8-kanałowe. Niezależność kanałów sprawdzisz w kroku 3."
            : _panel.Devices.Any(d => d.ChannelCount == 6)
                ? "Znaleziono wyjście 5.1. Pełne 7.1 wymaga 8 kanałów."
                : "Nie wykryto wyjścia 8-kanałowego.";
        Detection.Text = format + " " + (_panel.Cables.Count switch
        {
            0 => "Nie wykryto VB-CABLE.",
            1 => "Wykryto VB-CABLE.",
            _ => "Wybierz właściwy kabel w kroku 2."
        });
    }

    private void OnDetectClick(object sender, RoutedEventArgs e)
    {
        _panel.RefreshDevicesCommand.Execute(null);
        ShowDetection();
    }

    private void OnOpenDownloadClick(object sender, RoutedEventArgs e) => _devices.OpenVbCableDownloadPage();
    private void OnOpenSoundPanelClick(object sender, RoutedEventArgs e) => _devices.OpenSoundControlPanel();
    private void OnOpenSpatialClick(object sender, RoutedEventArgs e) => _devices.OpenSpatialSoundSettings();
}
