using System.Diagnostics;
using System.Windows;

namespace LabSuite;

public partial class DetailsFenster : Window
{
    private readonly LabKarte _karte;

    public DetailsFenster(LabKarte karte)
    {
        InitializeComponent();
        InhaltScroll.MaxHeight = Math.Max(160, SystemParameters.WorkArea.Height - 160);
        _karte = karte;
        NameText.Text = karte.Eintrag.Name;
        BeschreibungText.Text = karte.Eintrag.Beschreibung;
        StatusText.Text = "Status: " + karte.StatusText;
        VersionText.Text = karte.VersionsText;
        if (!string.IsNullOrEmpty(karte.Befund.Ordner))
            OrdnerText.Text = (karte.Befund.Portable ? "Portabler Ordner, nicht von der Suite verwaltet: " : "Ordner: ") + karte.Befund.Ordner;
        else
            OrdnerText.Visibility = Visibility.Collapsed;
        if (!string.IsNullOrEmpty(karte.Eintrag.Seite))
            SeiteText.Text = karte.Eintrag.Seite;
        else
            SeiteText.Visibility = Visibility.Collapsed;
        if (!string.IsNullOrEmpty(karte.FehlerText))
            FehlerText.Text = karte.FehlerText;
        else
            FehlerText.Visibility = Visibility.Collapsed;
        OrdnerKnopf.IsEnabled = !string.IsNullOrEmpty(karte.Befund.Ordner) && Directory.Exists(karte.Befund.Ordner);
    }

    private void Ordner_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = "\"" + _karte.Befund.Ordner + "\"",
            UseShellExecute = true
        });
    }

    private void Schliessen_Click(object sender, RoutedEventArgs e) => Close();
}
