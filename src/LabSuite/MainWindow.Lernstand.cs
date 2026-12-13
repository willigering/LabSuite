using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using DevSuite.Speicherung;
using Microsoft.Win32;

namespace LabSuite;

public partial class MainWindow
{
    private bool lernstandFelderWerdenGesetzt;

    private static string LokalerLernstandStandard() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GeringDigital", "DEV-Suite-Lernstand");

    private static GlobalerLernstand.Einstellung LernstandStandard()
    {
        var oneDrive = GlobalerLernstand.OneDrive();
        return oneDrive is null
            ? new("Lokal", LokalerLernstandStandard())
            : new("OneDrive", Path.Combine(oneDrive, "DEV-Suite"));
    }

    private void LernstandAnzeigen()
    {
        try
        {
            var gespeichert = GlobalerLernstand.Lesen();
            LernstandFelderSetzen(gespeichert ?? LernstandStandard());
            LernstandAktiv.Text = gespeichert is null
                ? "Aktiver Ordner: keiner gewählt. Jedes Modul speichert lokal in seinem eigenen Ordner."
                : "Aktiver Ordner: " + gespeichert.Ordner + (Directory.Exists(gespeichert.Ordner)
                    ? ""
                    : " (gerade nicht erreichbar – die Module speichern solange lokal weiter und gleichen beim nächsten Start ab)");
            LernstandStatus.Text = gespeichert is null
                ? "Empfohlener Ordner. Wähle oder übernimm ihn, um ihn für alle Module zu aktivieren."
                : "Globaler Ordner aktiv. Laufende Module übernehmen Änderungen nach einem Neustart.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            LernstandFelderSetzen(LernstandStandard());
            LernstandAktiv.Text = "Aktiver Ordner: unbekannt (Einstellung nicht lesbar).";
            LernstandStatus.Text = "Die bisherige Einstellung konnte nicht gelesen werden. Bitte wähle den Ordner erneut.";
        }
    }

    private void LernstandFelderSetzen(GlobalerLernstand.Einstellung einstellung)
    {
        lernstandFelderWerdenGesetzt = true;
        LernstandArt.SelectedItem = LernstandArt.Items.OfType<ComboBoxItem>()
            .FirstOrDefault(eintrag => Equals(eintrag.Tag, einstellung.Art)) ?? LernstandArt.Items[0];
        lernstandFelderWerdenGesetzt = false;
        LernstandPfad.Text = einstellung.Ordner;
        LernstandHinweisAktualisieren();
    }

    private void LernstandArt_Geaendert(object sender, SelectionChangedEventArgs e)
    {
        if (LernstandPfad is null || lernstandFelderWerdenGesetzt) return;
        LernstandPfad.Text = ((LernstandArt.SelectedItem as ComboBoxItem)?.Tag as string) switch
        {
            "OneDrive" when GlobalerLernstand.OneDrive() is { } oneDrive => Path.Combine(oneDrive, "DEV-Suite"),
            "Lokal" => LokalerLernstandStandard(),
            _ => ""
        };
        LernstandHinweisAktualisieren();
        LernstandStatus.Text = "Wähle einen Ordner oder übernimm den angezeigten Pfad.";
    }

    private void LernstandHinweisAktualisieren()
    {
        if (LernstandPfad is null || LernstandHinweis is null) return;
        LernstandHinweis.Text = ((LernstandArt.SelectedItem as ComboBoxItem)?.Tag as string) switch
        {
            "OneDrive" or "Cloud" => "Dein Cloud-Dienst synchronisiert den Lernstand zwischen Rechnern. Arbeite im selben Modul nur auf einem Rechner gleichzeitig.",
            "Netzwerk" => "Alle Rechner mit Zugriff verwenden diesen Ordner. Arbeite im selben Modul nur auf einem Rechner gleichzeitig.",
            _ => "Der Lernstand liegt auf diesem Rechner."
        };
    }

    private void LernstandWaehlen_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Globalen Lernstand-Ordner wählen" };
        if (Directory.Exists(LernstandPfad.Text)) dialog.InitialDirectory = LernstandPfad.Text;
        if (dialog.ShowDialog(this) == true)
        {
            LernstandPfad.Text = dialog.FolderName;
            LernstandStatus.Text = "Entwurf: Dieser Ordner ist noch nicht aktiv. Wähle „Speicherort übernehmen“, um ihn zu speichern.";
        }
    }

    private void LernstandStandard_Click(object sender, RoutedEventArgs e)
    {
        LernstandFelderSetzen(LernstandStandard());
        LernstandStatus.Text = "Entwurf: Der Vorschlag ist noch nicht aktiv. Wähle „Speicherort übernehmen“, um ihn zu speichern.";
    }

    private void LernstandSpeichern_Click(object sender, RoutedEventArgs e) => LernstandUebernehmen();

    private void LernstandUebernehmen()
    {
        try
        {
            var art = (LernstandArt.SelectedItem as ComboBoxItem)?.Tag as string ?? "Lokal";
            GlobalerLernstand.Speichern(art, LernstandPfad.Text);
            LernstandAnzeigen();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            LernstandStatus.Text = "Der Ordner konnte nicht übernommen werden. Prüfe den Pfad und die Schreibrechte.";
        }
    }

    private void LernstandOeffnen_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var gespeichert = GlobalerLernstand.Lesen();
            if (gespeichert is null || !Directory.Exists(gespeichert.Ordner))
            {
                LernstandStatus.Text = "Der gespeicherte Ordner ist noch nicht eingerichtet oder gerade nicht erreichbar.";
                return;
            }
            Process.Start(new ProcessStartInfo(gespeichert.Ordner) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or System.Text.Json.JsonException)
        {
            LernstandStatus.Text = "Der gespeicherte Ordner konnte nicht geöffnet werden.";
        }
    }
}
