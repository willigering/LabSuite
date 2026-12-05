using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace LabSuite;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly List<LabKarte> _alle = new();
    private readonly GithubReleases _github;
    private readonly HttpClient _http;
    private readonly CancellationTokenSource _leben = new();
    private readonly Dictionary<string, SemaphoreSlim> _tore = new();
    private Einstellungen _einstellungen;
    private bool _prueft;
    private string _hinweis = "";
    private bool _leerSichtbar;
    private string _leerText = "";
    private string _anzahlText = "";
    private bool _platzhalterSichtbar = true;
    private bool _suiteUpdateSichtbar;
    private ReleaseInfo _suiteRelease;

    public MainWindow()
    {
        InitializeComponent();
        Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Ressourcen/logo.png", UriKind.Absolute));
        _http = GithubReleases.Erzeugen();
        _github = new GithubReleases(_http);
        _einstellungen = Einstellungen.Laden(Einstellungen.DateiPfad());
        foreach (var eintrag in Katalog.Alle)
        {
            _alle.Add(new LabKarte(eintrag));
            _tore[eintrag.Id] = new SemaphoreSlim(1, 1);
        }
        DataContext = this;
        foreach (var karte in _alle)
            karte.SetzeBefund(InstallationLesen(karte.Eintrag));
        Anwenden();
        StateChanged += (_, _) => MaximierenKnopf.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        Loaded += Fenster_Loaded;
        Closed += (_, _) => _leben.Cancel();
    }

    public event PropertyChangedEventHandler PropertyChanged;

    public ObservableCollection<LabKarte> Karten { get; } = new();
    public string Hinweis => _hinweis;
    public bool HinweisSichtbar => !string.IsNullOrWhiteSpace(_hinweis);
    public bool LeerSichtbar => _leerSichtbar;
    public string LeerText => _leerText;
    public string AnzahlText => _anzahlText;
    public bool PlatzhalterSichtbar => _platzhalterSichtbar;
    public bool SuiteUpdateSichtbar => _suiteUpdateSichtbar;

    private async void Fenster_Loaded(object sender, RoutedEventArgs e)
    {
        if (_einstellungen.UpdateBeimStart)
            await PruefenAlleAsync();
    }

    private void Sicht_Changed(object sender, RoutedEventArgs e) => Anwenden();

    private void Suche_TextChanged(object sender, TextChangedEventArgs e)
    {
        _platzhalterSichtbar = string.IsNullOrEmpty(Suche.Text);
        On(nameof(PlatzhalterSichtbar));
        Anwenden();
    }

    private async void Pruefen_Click(object sender, RoutedEventArgs e) => await PruefenAlleAsync();

    private async void SuiteAktualisieren_Click(object sender, RoutedEventArgs e) => await SuiteAktualisierenAsync();

    private async void AlleAktualisieren_Click(object sender, RoutedEventArgs e)
    {
        if (_prueft || _alle.Any(k => k.Beschaeftigt))
            return;
        await PruefenAlleAsync();
        var offen = _alle.Where(k => k.Zustand == LabZustand.UpdateVerfuegbar).ToList();
        if (offen.Count == 0)
        {
            SetzeHinweis("Kein Update vorhanden.");
            return;
        }
        foreach (var karte in offen)
            await InstallierenAsync(karte);
    }

    private async void Aktion_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not LabKarte karte)
            return;
        if (karte.Zustand == LabZustand.Installiert)
        {
            Oeffnen(karte.Eintrag.ExeName, karte.Befund.ExePfad, karte.Befund.Ordner);
            return;
        }
        await InstallierenAsync(karte);
    }

    private void Menue_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not LabKarte karte)
            return;
        var knopf = (FrameworkElement)sender;
        var menu = new ContextMenu();
        if (karte.Zustand == LabZustand.UpdateVerfuegbar && karte.Befund.ExeDa)
            menu.Items.Add(Eintrag("Öffnen", () => Oeffnen(karte.Eintrag.ExeName, karte.Befund.ExePfad, karte.Befund.Ordner)));
        menu.Items.Add(Eintrag("Details", () => Details(karte)));
        var ordner = Eintrag("Installationsordner", () => OrdnerOeffnen(karte.Befund.Ordner));
        ordner.IsEnabled = !string.IsNullOrEmpty(karte.Befund.Ordner) && Directory.Exists(karte.Befund.Ordner);
        menu.Items.Add(ordner);
        var weg = Eintrag("Deinstallieren", () => _ = DeinstallierenAsync(karte));
        weg.IsEnabled = karte.Befund.ExeDa && !string.IsNullOrEmpty(karte.Befund.QuietUninstall);
        menu.Items.Add(weg);
        knopf.ContextMenu = menu;
        menu.PlacementTarget = knopf;
        menu.IsOpen = true;
    }

    private void Einstellungen_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new EinstellungenFenster(_einstellungen) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            _einstellungen = dialog.Ergebnis;
            _einstellungen.Speichern(Einstellungen.DateiPfad());
            SetzeHinweis("Einstellungen gespeichert.");
        }
    }

    private void Minimieren_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximieren_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Schliessen_Click(object sender, RoutedEventArgs e) => Close();

    private async Task PruefenAlleAsync()
    {
        if (_prueft)
            return;
        _prueft = true;
        PruefenKnopf.IsEnabled = false;
        AlleKnopf.IsEnabled = false;
        SetzeHinweis("Updates werden geprüft …");
        try
        {
            var aufgaben = _alle.Select(k => PruefenAsync(k)).ToList();
            aufgaben.Add(SuitePruefenAsync());
            await Task.WhenAll(aufgaben);
            if (_leben.IsCancellationRequested)
                return;
            var hinweis = "";
            if (_alle.Any(k => k.Release != null && !string.IsNullOrEmpty(k.Release.Fehler) && k.Release.Fehler.Contains("zu viele", StringComparison.Ordinal)))
                hinweis = "GitHub ist gerade nicht erreichbar (zu viele Anfragen). Bitte später erneut prüfen.";
            var suiteNeu = _suiteRelease != null && _suiteRelease.Veroeffentlicht && Versionen.IstNeuer(_suiteRelease.Version, Produkt.Version);
            if (suiteNeu)
                hinweis = "Für die Lab Suite ist Version " + _suiteRelease.Version + " verfügbar.";
            _suiteUpdateSichtbar = suiteNeu;
            On(nameof(SuiteUpdateSichtbar));
            SetzeHinweis(hinweis);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (IsLoaded)
                SetzeHinweis("Die Update-Prüfung ist fehlgeschlagen: " + ex.Message);
        }
        finally
        {
            _prueft = false;
            if (IsLoaded)
            {
                PruefenKnopf.IsEnabled = true;
                AlleKnopf.IsEnabled = true;
            }
        }
    }

    private async Task PruefenAsync(LabKarte karte)
    {
        var tor = _tore[karte.Eintrag.Id];
        await tor.WaitAsync(_leben.Token);
        try
        {
            if (karte.Beschaeftigt)
                return;
            var info = await _github.Latest(karte.Eintrag, _leben.Token);
            if (_leben.IsCancellationRequested)
                return;
            await Dispatcher.InvokeAsync(() => karte.SetzeRelease(info));
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            tor.Release();
        }
    }

    private async Task SuitePruefenAsync()
    {
        try
        {
            _suiteRelease = await _github.Latest(Produkt.Suite, _leben.Token);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task InstallierenAsync(LabKarte karte)
    {
        var tor = _tore[karte.Eintrag.Id];
        if (!await tor.WaitAsync(0))
            return;
        try
        {
            if (karte.Release == null || string.IsNullOrEmpty(karte.Release.SetupUrl))
            {
                var info = await _github.Latest(karte.Eintrag, _leben.Token);
                karte.SetzeRelease(info);
            }
            if (karte.Release == null || string.IsNullOrEmpty(karte.Release.SetupUrl))
            {
                if (karte.Release != null && !karte.Release.Veroeffentlicht)
                    karte.BeendeLauf();
                else
                    karte.SetzeFehler(karte.Release?.Fehler ?? "Keine Installationsdatei gefunden.");
                return;
            }
            if (!WartenBisGeschlossen(karte.Eintrag.Name, karte.Eintrag.ExeName))
                return;

            karte.BeginneDownload();
            var ziel = Path.Combine(Path.GetTempPath(), "LabSuite", "downloads", karte.Eintrag.Id, karte.Eintrag.SetupName);
            var erwartet = await ErwartetePruefsumme(karte, _leben.Token);
            if (!erwartet.Vorhanden)
            {
                karte.SetzeFehler(erwartet.Konflikt
                    ? "Die Prüfsummen widersprechen sich. Der Download wurde nicht gestartet."
                    : "Für diese Datei fehlt die Prüfsumme. Der Download wurde nicht gestartet.");
                return;
            }
            var fortschritt = new Progress<(long Bisher, long Gesamt)>(stand =>
            {
                if (IsLoaded)
                    karte.SetzeFortschritt(stand.Bisher, stand.Gesamt > 0 ? stand.Gesamt : karte.Release.SetupGroesse);
            });
            await DateiDownload.Laden(_http, karte.Release.SetupUrl, ziel, fortschritt, _leben.Token);
            var ist = HashPruefung.Sha256Datei(ziel);
            if (!HashPruefung.Gleich(ist, erwartet.Hex))
            {
                TryDelete(ziel);
                karte.SetzeFehler("Die Prüfsumme stimmt nicht. Der Download wurde verworfen.");
                return;
            }
            karte.BeginneInstallation();
            var argumente = InstallBefehl.Argumente(
                karte.Befund.RegistryDa,
                Installation.Zielordner(_einstellungen.InstallationsOrt, karte.Eintrag.StandardOrdner));
            var prozess = Process.Start(new ProcessStartInfo
            {
                FileName = ziel,
                Arguments = argumente,
                UseShellExecute = true
            });
            if (prozess != null)
                await prozess.WaitForExitAsync(_leben.Token);
            await Task.Delay(400, _leben.Token);
            var befund = InstallationLesen(karte.Eintrag);
            karte.SetzeBefund(befund);
            karte.BeendeLauf();
            Anwenden();
            if (!befund.ExeDa)
                karte.SetzeFehler("Die Installation wurde abgebrochen. Wenn das Lab noch läuft, schließe es und versuche es erneut.");
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (IsLoaded)
                karte.SetzeFehler("Das hat nicht geklappt: " + ex.Message);
        }
        finally
        {
            tor.Release();
        }
    }

    private async Task<HashErwartung> ErwartetePruefsumme(LabKarte karte, CancellationToken ct)
    {
        string sidecar = null;
        if (!string.IsNullOrEmpty(karte.Release.ShaUrl))
        {
            try { sidecar = await _github.Text(karte.Release.ShaUrl, ct); }
            catch (HttpRequestException) { sidecar = null; }
        }
        return HashPruefung.Erwarten(karte.Release.Digest, sidecar);
    }

    private async Task DeinstallierenAsync(LabKarte karte)
    {
        var teile = BefehlTeilen.Teilen(karte.Befund.QuietUninstall);
        if (string.IsNullOrEmpty(teile.Datei) || !File.Exists(teile.Datei))
        {
            Dialoge.Hinweis(this, "Deinstallieren", "Der Deinstaller wurde nicht gefunden.");
            return;
        }
        var ja = Dialoge.Frage(
            this,
            karte.Eintrag.Name + " deinstallieren",
            karte.Eintrag.Name + " wirklich deinstallieren?\n\nLernstand, Projekte, Notizen und Einstellungen bleiben erhalten.",
            "Deinstallieren",
            "Abbrechen");
        if (!ja)
            return;
        if (!WartenBisGeschlossen(karte.Eintrag.Name, karte.Eintrag.ExeName))
            return;
        var argumente = string.IsNullOrEmpty(teile.Argumente) ? "/S" : teile.Argumente;
        var prozess = Process.Start(new ProcessStartInfo
        {
            FileName = teile.Datei,
            Arguments = argumente,
            UseShellExecute = true
        });
        if (prozess != null)
            await prozess.WaitForExitAsync();
        await Task.Delay(400);
        karte.SetzeBefund(InstallationLesen(karte.Eintrag));
        Anwenden();
    }

    private bool WartenBisGeschlossen(string name, string exeName)
    {
        var prozess = Path.GetFileNameWithoutExtension(exeName);
        if (Process.GetProcessesByName(prozess).Length == 0)
            return true;
        var nochmal = Dialoge.Frage(
            this,
            name + " läuft noch",
            name + " läuft noch.\n\nBitte schließe " + name + ", damit der Lernstand gespeichert wird. Danach kannst du es erneut versuchen.",
            "Erneut prüfen",
            "Abbrechen");
        if (!nochmal)
            return false;
        return Process.GetProcessesByName(prozess).Length == 0;
    }

    private void Oeffnen(string exeName, string exePfad, string ordner)
    {
        if (string.IsNullOrEmpty(exePfad) || !File.Exists(exePfad))
        {
            Dialoge.Hinweis(this, "Öffnen", "Die Programmdatei wurde nicht gefunden.");
            return;
        }
        Process.Start(new ProcessStartInfo
        {
            FileName = exePfad,
            UseShellExecute = true,
            WorkingDirectory = string.IsNullOrEmpty(ordner) ? Path.GetDirectoryName(exePfad) : ordner
        });
    }

    private static void OrdnerOeffnen(string ordner)
    {
        if (string.IsNullOrEmpty(ordner) || !Directory.Exists(ordner))
            return;
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = "\"" + ordner + "\"",
            UseShellExecute = true
        });
    }

    private static MenuItem Eintrag(string text, Action aktion)
    {
        var punkt = new MenuItem { Header = text };
        punkt.Click += (_, _) => aktion();
        return punkt;
    }

    private void Details(LabKarte karte)
    {
        var dialog = new DetailsFenster(karte) { Owner = this };
        dialog.ShowDialog();
    }

    private static InstallationsBefund InstallationLesen(LabEintrag eintrag)
    {
        return Installation.Lesen(
            eintrag,
            RegistryWert,
            File.Exists,
            pfad =>
            {
                try
                {
                    var info = FileVersionInfo.GetVersionInfo(pfad);
                    var version = string.IsNullOrWhiteSpace(info.ProductVersion) ? info.FileVersion : info.ProductVersion;
                    return version;
                }
                catch (IOException)
                {
                    return null;
                }
            });
    }

    private static string RegistryWert(string schluessel, string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(schluessel);
        return key?.GetValue(name) as string;
    }

    private void Anwenden()
    {
        if (!IsLoaded && Karten.Count == 0 && _alle.Count == 0)
            return;
        var suche = Suche?.Text ?? "";
        var nurMeine = Meine?.IsChecked == true;
        Karten.Clear();
        foreach (var karte in _alle)
        {
            if (Filter.Passt(karte.Eintrag.Name, karte.Eintrag.Beschreibung, karte.Eintrag.Kurz, karte.Eintrag.Kuerzel, karte.Befund.ExeDa, nurMeine, suche))
                Karten.Add(karte);
        }
        _leerSichtbar = Karten.Count == 0;
        _leerText = nurMeine
            ? "Noch kein Lab installiert. Unter „Alle Labs“ kannst du eines installieren."
            : "Kein Lab passt zur Suche.";
        var n = Karten.Count;
        var wort = n == 1 ? "Lab" : "Labs";
        _anzahlText = nurMeine && string.IsNullOrWhiteSpace(suche)
            ? n + " " + wort + " installiert"
            : n + " " + wort + " verfügbar";
        On(nameof(LeerSichtbar));
        On(nameof(LeerText));
        On(nameof(AnzahlText));
    }

    private void SetzeHinweis(string text)
    {
        _hinweis = text ?? "";
        On(nameof(Hinweis));
        On(nameof(HinweisSichtbar));
    }

    private void On([CallerMemberName] string name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private static void TryDelete(string pfad)
    {
        try { if (File.Exists(pfad)) File.Delete(pfad); } catch (IOException) { }
    }

    public async Task SuiteAktualisierenAsync()
    {
        if (_suiteRelease == null || string.IsNullOrEmpty(_suiteRelease.SetupUrl))
            return;
        if (!Dialoge.Frage(this, "Lab Suite aktualisieren", "Die Lab Suite wird geschlossen und aktualisiert.\n\nDie Lernstände der Labs bleiben erhalten.", "Aktualisieren", "Abbrechen"))
            return;
        var eintrag = Produkt.Suite;
        var befund = InstallationLesen(eintrag);
        var ziel = Path.Combine(Path.GetTempPath(), "LabSuite", "downloads", "labsuite", eintrag.SetupName);
        SetzeHinweis("Die Lab Suite wird heruntergeladen …");
        string sidecar = null;
        if (!string.IsNullOrEmpty(_suiteRelease.ShaUrl))
            sidecar = await _github.Text(_suiteRelease.ShaUrl, _leben.Token);
        var erwartet = HashPruefung.Erwarten(_suiteRelease.Digest, sidecar);
        if (!erwartet.Vorhanden)
        {
            SetzeHinweis(erwartet.Konflikt ? "Die Prüfsummen der Suite widersprechen sich." : "Für die Suite fehlt die Prüfsumme.");
            return;
        }
        await DateiDownload.Laden(_http, _suiteRelease.SetupUrl, ziel, null, _leben.Token);
        if (!HashPruefung.Gleich(HashPruefung.Sha256Datei(ziel), erwartet.Hex))
        {
            TryDelete(ziel);
            SetzeHinweis("Die Prüfsumme der Suite stimmt nicht. Der Download wurde verworfen.");
            return;
        }
        var argumente = InstallBefehl.Argumente(befund.RegistryDa, Installation.Zielordner(_einstellungen.InstallationsOrt, eintrag.StandardOrdner));
        var befehl = "/c ping 127.0.0.1 -n 4 > nul & \"" + ziel + "\" " + argumente;
        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = befehl,
            UseShellExecute = false,
            CreateNoWindow = true
        });
        Application.Current.Shutdown();
    }
}
