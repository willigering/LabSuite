using System.Windows;

namespace LabSuite;

public partial class EinstellungenFenster : Window
{
    private readonly Einstellungen _vorhanden;

    public EinstellungenFenster(Einstellungen vorhanden)
    {
        InitializeComponent();
        InhaltScroll.MaxHeight = Math.Max(160, SystemParameters.WorkArea.Height - 120);
        _vorhanden = vorhanden;
        Ort.Text = string.IsNullOrWhiteSpace(vorhanden?.InstallationsOrt) ? Einstellungen.StandardOrt() : vorhanden.InstallationsOrt;
        BeimStart.IsChecked = vorhanden == null || vorhanden.UpdateBeimStart;
    }

    public Einstellungen Ergebnis { get; private set; }

    private void Durchsuchen_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "Installationsort",
            InitialDirectory = Directory.Exists(Ort.Text) ? Ort.Text : Einstellungen.StandardOrt()
        };
        if (dialog.ShowDialog(this) == true)
            Ort.Text = dialog.FolderName;
    }

    private void Speichern_Click(object sender, RoutedEventArgs e)
    {
        var ort = (Ort.Text ?? "").Trim();
        if (ort.Length == 0)
        {
            Dialoge.Hinweis(this, "Einstellungen", "Bitte einen Installationsort angeben.");
            return;
        }
        try
        {
            Directory.CreateDirectory(ort);
        }
        catch (Exception ex)
        {
            Dialoge.Hinweis(this, "Einstellungen", "Der Ordner lässt sich nicht anlegen: " + ex.Message);
            return;
        }
        Ergebnis = new Einstellungen
        {
            InstallationsOrt = ort,
            UpdateBeimStart = BeimStart.IsChecked == true,
            PortablePfade = _vorhanden?.PortablePfade ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        };
        DialogResult = true;
    }

    private void Abbrechen_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
