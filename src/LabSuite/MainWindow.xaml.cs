using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace LabSuite;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private enum Ansicht { Alle, Installiert, Updates, Downloads, Einstellungen, Lernstand }

    private static readonly Brush PunktBereit = Frost(Color.FromRgb(0x3F, 0xCB, 0x6E));
    private static readonly Brush PunktArbeit = Frost(Color.FromRgb(0xC0, 0x84, 0xFC));
    private static readonly Brush PunktFehler = Frost(Color.FromRgb(0xF0, 0x71, 0x78));

    private readonly List<LabKarte> _alle = new();
    private readonly GithubReleases _github;
    private readonly HttpClient _http;
    private readonly CancellationTokenSource _leben = new();
    private readonly Dictionary<string, SemaphoreSlim> _tore = new();
    private readonly Dictionary<string, CancellationTokenSource> _abbruch = new();
    private readonly Dictionary<string, string> _downloadZiele = new();
    private Einstellungen _einstellungen;
    private bool _prueft;
    private bool _leerSichtbar;
    private bool _kompakt;
    private string _leerText = "";
    private string _statusZeile = "Bereit";
    private Brush _statusPunkt = PunktBereit;
    private bool _suiteUpdateVerfuegbar;
    private bool _suiteAktualisiert;
    private bool _platzhalterSichtbar = true;
    private ReleaseInfo _suiteRelease;
    private Ansicht _ansicht = Ansicht.Alle;

    public MainWindow()
    {
        InitializeComponent();
        LernstandAnzeigen();
        // Kleine oder skalierte Bildschirme: Das Fenster darf nie größer als der Arbeitsbereich starten.
        var flaeche = SystemParameters.WorkArea;
        MinWidth = Math.Min(MinWidth, flaeche.Width);
        MinHeight = Math.Min(MinHeight, flaeche.Height);
        Width = Math.Min(Width, flaeche.Width);
        Height = Math.Min(Height, flaeche.Height);
        Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/Ressourcen/logo.png", UriKind.Absolute));
        _http = GithubReleases.Erzeugen();
        _github = new GithubReleases(_http);
        _einstellungen = Einstellungen.Laden(Einstellungen.DateiPfad());
        foreach (var eintrag in Katalog.Alle)
        {
            var karte = new LabKarte(eintrag);
            karte.PropertyChanged += Karte_Geaendert;
            _alle.Add(karte);
            _tore[eintrag.Id] = new SemaphoreSlim(1, 1);
        }
        DataContext = this;
        foreach (var karte in _alle)
            karte.SetzeBefund(InstallationLesen(karte.Eintrag));
        LadeEinstellungenFelder();
        Anwenden();
        Zaehler();
        StateChanged += (_, _) => MaximierenKnopf.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        Loaded += Fenster_Loaded;
        Closed += (_, _) => _leben.Cancel();
    }

    public event PropertyChangedEventHandler PropertyChanged;

    public ObservableCollection<LabKarte> Karten { get; } = new();
    public ObservableCollection<DownloadPosten> Downloads { get; } = new();
    public ObservableCollection<string> PortableListe { get; } = new();
    public bool LeerSichtbar => _leerSichtbar;
    public string LeerText => _leerText;
    public bool PlatzhalterSichtbar => _platzhalterSichtbar;
    public string SuiteVersion => "v" + Produkt.Version;
    public bool SuiteUpdateAktiv => _suiteUpdateVerfuegbar && !_prueft && !_suiteAktualisiert;
    public bool Kompakt => _kompakt;
    public GridLength SeitenBreite => _kompakt ? new GridLength(72) : new GridLength(224);
    public string StatusZeile => _statusZeile;
    public Brush StatusPunkt => _statusPunkt;
    public int AnzahlAlle => _alle.Count;
    public int AnzahlInstalliert => _alle.Count(k => k.Befund.ExeDa);
    public int AnzahlUpdates => _alle.Count(k => k.Zustand == LabZustand.UpdateVerfuegbar);
    public string Untertitel
    {
        get
        {
            var update = AnzahlUpdates switch
            {
                0 => "kein Update verfügbar",
                1 => "1 Update verfügbar",
                _ => AnzahlUpdates + " Updates verfügbar"
            };
            return AnzahlAlle + " Anwendungen · " + AnzahlInstalliert + " installiert · " + update;
        }
    }
    public string FussZeile => AnzahlInstalliert + " von " + AnzahlAlle + " Anwendungen installiert";
    public string Ueberschrift => _ansicht switch
    {
        Ansicht.Installiert => "Installiert",
        Ansicht.Updates => "Updates",
        Ansicht.Downloads => "Downloads",
        Ansicht.Lernstand => "Lernstand & Synchronisation",
        Ansicht.Einstellungen => "Einstellungen",
        _ => "Anwendungen"
    };
    public bool LernstandSichtbar => _ansicht == Ansicht.Lernstand;
    public bool AppsSichtbar => _ansicht is Ansicht.Alle or Ansicht.Installiert or Ansicht.Updates;
    public bool DownloadsSichtbar => _ansicht == Ansicht.Downloads;
    public bool EinstellungenSichtbar => _ansicht == Ansicht.Einstellungen;
    public bool AlleAktualisierenAktiv => !_prueft && !_suiteAktualisiert && AnzahlUpdates > 0;
    public bool DownloadsLeer => Downloads.Count == 0;
    public bool DownloadsErledigtSichtbar => Downloads.Any(p => p.Beendet);

    private async void Fenster_Loaded(object sender, RoutedEventArgs e)
    {
        Fenster_SizeChanged(this, null);
        ZeigeLetztesUpdateErgebnis();
        ZuletztZeichnen();
        if (_einstellungen.UpdateBeimStart)
            await PruefenAlleAsync();
    }

    /// <summary>Ist das letzte Suite-Update gescheitert, steht der Grund beim nächsten Start hier (die bisherige Version läuft weiter).</summary>
    private void ZeigeLetztesUpdateErgebnis()
    {
        try
        {
            var datei = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LabSuite", SuiteUpdateStatus.DateiName);
            if (!File.Exists(datei))
                return;
            var status = SuiteUpdateStatus.Lesen(File.ReadAllText(datei));
            var text = status?.FehlerText();
            File.Delete(datei);
            if (text == null)
                return;
            SetzeStatus(text, false, true);
            Dialoge.Hinweis(this, "DEV Suite Update", text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    // Manuelle Wahl der Seitenleiste; null = automatisch nach Fensterbreite. Gilt für diese Sitzung.
    private bool? _seitenleisteManuell;

    private void Seitenleiste_Click(object sender, RoutedEventArgs e)
    {
        _seitenleisteManuell = !_kompakt;
        Fenster_SizeChanged(this, null);
    }

    private void Fenster_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var kompakt = _seitenleisteManuell ?? KartenRaster.Kompakt(ActualWidth);
        if (kompakt != _kompakt)
        {
            _kompakt = kompakt;
            On(nameof(Kompakt));
            On(nameof(SeitenBreite));
        }
        var spalten = KartenRaster.Spalten(ActualWidth, kompakt);
        var raster = FindeRaster(KartenListe);
        if (raster != null && raster.Columns != spalten)
            raster.Columns = spalten;
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded && sender != NavAlle)
            return;
        if (sender == NavInstalliert)
            _ansicht = Ansicht.Installiert;
        else if (sender == NavUpdates)
            _ansicht = Ansicht.Updates;
        else if (sender == NavDownloads)
            _ansicht = Ansicht.Downloads;
        else if (sender == NavLernstand)
            _ansicht = Ansicht.Lernstand;
        else if (sender == NavEinstellungen)
            _ansicht = Ansicht.Einstellungen;
        else
            _ansicht = Ansicht.Alle;
        if (_ansicht == Ansicht.Einstellungen)
            LadeEinstellungenFelder();
        MeldeAnsicht();
        if (IsLoaded)
            Anwenden();
    }

    private void Suche_TextChanged(object sender, TextChangedEventArgs e)
    {
        _platzhalterSichtbar = string.IsNullOrEmpty(Suche.Text);
        On(nameof(PlatzhalterSichtbar));
        if (SucheKompakt != null && SucheKompakt.Text != Suche.Text)
            SucheKompakt.Text = Suche.Text;
        // Die Suche steht jetzt in der Seitenleiste und ist überall erreichbar.
        // Wer auf einer Seite ohne App-Liste tippt, bekommt die Treffer unter "Alle Apps".
        if (IsLoaded && !AppsSichtbar && !string.IsNullOrEmpty(Suche.Text))
        {
            NavAlle.IsChecked = true;
            return;
        }
        Anwenden();
    }

    private void SucheKompakt_Click(object sender, RoutedEventArgs e) => SucheKompaktFenster.IsOpen = true;

    private void SucheKompakt_Opened(object sender, EventArgs e)
    {
        SucheKompakt.Text = Suche.Text;
        SucheKompakt.CaretIndex = SucheKompakt.Text.Length;
        Dispatcher.BeginInvoke(() => Keyboard.Focus(SucheKompakt), System.Windows.Threading.DispatcherPriority.Input);
    }

    private void SucheKompakt_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (Suche.Text != SucheKompakt.Text)
            Suche.Text = SucheKompakt.Text;
    }

    private void SucheKompakt_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Escape)
        {
            SucheKompaktFenster.IsOpen = false;
            SucheKompaktKnopf.Focus();
            e.Handled = true;
        }
    }

    private async void Pruefen_Click(object sender, RoutedEventArgs e) => await PruefenAlleAsync();

    private async void SuiteAktualisieren_Click(object sender, RoutedEventArgs e) => await SuiteAktualisierenAsync();

    private async void AlleAktualisieren_Click(object sender, RoutedEventArgs e)
    {
        if (_prueft || _suiteAktualisiert || _alle.Any(k => k.Beschaeftigt))
            return;
        var vollstaendig = await PruefenAlleAsync();
        if (_leben.IsCancellationRequested)
            return;
        var offen = _alle.Where(k => k.Zustand == LabZustand.UpdateVerfuegbar).ToList();
        if (offen.Count == 0)
        {
            if (vollstaendig && !_suiteUpdateVerfuegbar)
                SetzeStatus("Kein Update vorhanden.", false);
            return;
        }
        foreach (var karte in offen)
            await InstallierenAsync(karte);
    }

    private async void Aktion_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not LabKarte karte)
            return;
        if (karte.Zustand == LabZustand.Fehler && (karte.Release == null || string.IsNullOrEmpty(karte.Release.SetupUrl)))
        {
            await PruefenAsync(karte);
            if (karte.Release == null || string.IsNullOrEmpty(karte.Release.SetupUrl) || karte.Zustand == LabZustand.NochNichtVeroeffentlicht)
                return;
        }
        await InstallierenAsync(karte);
    }

    private void Oeffnen_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not LabKarte karte)
            return;
        Oeffnen(karte);
    }

    private async void Erneut_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not LabKarte karte)
            return;
        await PruefenAsync(karte);
    }

    private void Abbrechen_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not LabKarte karte)
            return;
        BrichtAb(karte);
    }

    private void DownloadAbbrechen_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not DownloadPosten posten)
            return;
        var karte = _alle.FirstOrDefault(k => k.Eintrag.Id == posten.Id);
        if (karte != null)
            BrichtAb(karte);
    }

    private void DownloadAusblenden_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not DownloadPosten posten || !posten.Beendet)
            return;
        Downloads.Remove(posten);
        On(nameof(DownloadsLeer));
        On(nameof(DownloadsErledigtSichtbar));
    }

    private void DownloadsAufraeumen_Click(object sender, RoutedEventArgs e)
    {
        foreach (var fertig in Downloads.Where(p => p.Beendet).ToList())
            Downloads.Remove(fertig);
        On(nameof(DownloadsLeer));
        On(nameof(DownloadsErledigtSichtbar));
    }

    private async void DownloadWiederholen_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not DownloadPosten posten)
            return;
        var karte = _alle.FirstOrDefault(k => k.Eintrag.Id == posten.Id);
        if (karte != null)
            await InstallierenAsync(karte);
    }

    private void Menue_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not LabKarte karte)
            return;
        var knopf = (FrameworkElement)sender;
        var menu = new ContextMenu();
        if (karte.Befund.ExeDa)
            menu.Items.Add(Eintrag("Öffnen", () => Oeffnen(karte)));
        menu.Items.Add(Eintrag("Details", () => Details(karte)));
        if (!string.IsNullOrWhiteSpace(karte.Eintrag.Seite))
            menu.Items.Add(Eintrag("Produktseite", () => Prozess(karte.Eintrag.Seite, null)));
        var ordner = Eintrag("Installationsordner", () => OrdnerOeffnen(karte.Befund.Ordner));
        ordner.IsEnabled = !string.IsNullOrEmpty(karte.Befund.Ordner) && Directory.Exists(karte.Befund.Ordner);
        menu.Items.Add(ordner);
        menu.Items.Add(Eintrag("Portablen Ordner hinzufügen", () => PortableHinzufuegen(karte)));
        var wegPortabel = Eintrag("Portablen Pfad entfernen", () => PortableEntfernen(karte));
        wegPortabel.IsEnabled = !string.IsNullOrWhiteSpace(_einstellungen.PortablePfad(karte.Eintrag.Id));
        menu.Items.Add(wegPortabel);
        var weg = Eintrag("Deinstallieren", () => _ = DeinstallierenAsync(karte));
        weg.IsEnabled = karte.Befund.ExeDa && !karte.Befund.Portable && !string.IsNullOrEmpty(karte.Befund.QuietUninstall);
        menu.Items.Add(weg);
        knopf.ContextMenu = menu;
        menu.PlacementTarget = knopf;
        menu.IsOpen = true;
    }

    private void Minimieren_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximieren_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void Schliessen_Click(object sender, RoutedEventArgs e) => Close();

    private void OrtDurchsuchen_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Installationsort",
            InitialDirectory = Directory.Exists(InstallOrt.Text) ? InstallOrt.Text : Einstellungen.StandardOrt()
        };
        if (dialog.ShowDialog(this) == true)
            InstallOrt.Text = dialog.FolderName;
    }

    private void EinstellungenSpeichern_Click(object sender, RoutedEventArgs e)
    {
        var ort = (InstallOrt.Text ?? "").Trim();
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
        _einstellungen.InstallationsOrt = ort;
        _einstellungen.UpdateBeimStart = UpdateStart.IsChecked == true;
        _einstellungen.Speichern(Einstellungen.DateiPfad());
        SetzeStatus("Einstellungen gespeichert.", false);
    }

    private async Task<bool> PruefenAlleAsync()
    {
        if (_prueft || _suiteAktualisiert)
            return false;
        _prueft = true;
        On(nameof(SuiteUpdateAktiv));
        PruefenKnopf.IsEnabled = false;
        On(nameof(AlleAktualisierenAktiv));
        SetzeStatus("Updates werden geprüft …", true);
        try
        {
            var aufgaben = _alle.Select(k => PruefenAsync(k)).ToList();
            aufgaben.Add(SuitePruefenAsync());
            await Task.WhenAll(aufgaben);
            if (_leben.IsCancellationRequested)
                return false;

            var suiteNeu = _suiteRelease != null && _suiteRelease.Veroeffentlicht && !string.IsNullOrEmpty(_suiteRelease.SetupUrl)
                && Versionen.IstNeuer(_suiteRelease.Version, Produkt.Version);
            _suiteUpdateVerfuegbar = suiteNeu;
            On(nameof(SuiteUpdateAktiv));
            var fehlgeschlagen = _alle.Where(k => !string.IsNullOrEmpty(k.Release?.Fehler)).ToList();
            var suiteFehler = _suiteRelease?.Fehler;
            if (fehlgeschlagen.Any(k => k.Release.Fehler.Contains("zu viele", StringComparison.Ordinal)))
                SetzeStatus("GitHub hat zu viele Anfragen erhalten. Bitte später erneut prüfen.", false, true);
            else if (fehlgeschlagen.Count > 0)
                SetzeStatus("Updateprüfung fehlgeschlagen für " + string.Join(", ", fehlgeschlagen.Select(k => k.Eintrag.Name)) + ".", false, true);
            else if (!string.IsNullOrEmpty(suiteFehler))
                SetzeStatus("Updateprüfung der DEV Suite: " + suiteFehler, false, true);
            else if (suiteNeu)
                SetzeStatus("Für die DEV Suite ist Version " + _suiteRelease.Version + " verfügbar.", true);
            else
                SetzeStatus("Bereit", false);
            return fehlgeschlagen.Count == 0 && string.IsNullOrEmpty(suiteFehler);
        }
        catch (OperationCanceledException) when (_leben.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception ex)
        {
            if (IsLoaded)
                SetzeStatus("Die Update-Prüfung ist fehlgeschlagen: " + ex.Message, false, true);
            return false;
        }
        finally
        {
            _prueft = false;
            On(nameof(SuiteUpdateAktiv));
            if (IsLoaded)
            {
                PruefenKnopf.IsEnabled = true;
                On(nameof(AlleAktualisierenAktiv));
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

    /// <summary>Höchstdauer eines stillen Setups. Danach bleibt der Eintrag nicht ewig auf „Installieren“ stehen.</summary>
    private static readonly TimeSpan InstallerZeitgrenze = TimeSpan.FromMinutes(10);

    private async Task InstallierenAsync(LabKarte karte)
    {
        if (_suiteAktualisiert)
            return;
        var tor = _tore[karte.Eintrag.Id];
        if (!await tor.WaitAsync(0))
            return;
        string ziel = null;
        CancellationTokenSource laden = null;
        DownloadPosten posten = null;

        // Jeder Fehlerweg setzt Karte und Download-Eintrag gemeinsam, damit beide denselben Endzustand zeigen.
        void Scheitern(string text)
        {
            karte.SetzeFehler(text);
            posten?.Scheitern(text);
        }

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

            laden = CancellationTokenSource.CreateLinkedTokenSource(_leben.Token);
            _abbruch[karte.Eintrag.Id] = laden;
            karte.BeginneDownload();
            posten = MerkeDownload(karte);
            ziel = DownloadPfade.DateiEindeutig(Path.GetTempPath(), karte.Eintrag.Id, karte.Eintrag.SetupName, DownloadPfade.NeuerLauf());
            _downloadZiele[karte.Eintrag.Id] = ziel;
            var erwartet = await ErwartetePruefsumme(karte, laden.Token);
            if (laden.IsCancellationRequested)
                throw new OperationCanceledException(laden.Token);
            if (!erwartet.Vorhanden)
            {
                Scheitern(erwartet.Konflikt
                    ? "Die Prüfsummen widersprechen sich. Der Download wurde nicht gestartet."
                    : "Für diese Datei fehlt die Prüfsumme. Der Download wurde nicht gestartet.");
                return;
            }
            var fortschritt = new Progress<(long Bisher, long Gesamt)>(stand =>
            {
                if (IsLoaded)
                    karte.SetzeFortschritt(stand.Bisher, stand.Gesamt > 0 ? stand.Gesamt : karte.Release.SetupGroesse);
            });
            await DateiDownload.Laden(_http, karte.Release.SetupUrl, ziel, fortschritt, laden.Token);
            if (laden.IsCancellationRequested)
                throw new OperationCanceledException(laden.Token);

            // Schritt 2: Prüfen. Die Summe wird außerhalb des Oberflächen-Threads berechnet.
            karte.BeginnePruefung();
            posten.BeginnePruefung();
            var ist = await Task.Run(() => HashPruefung.Sha256Datei(ziel), laden.Token);
            await Task.Delay(500, laden.Token);
            if (!HashPruefung.Gleich(ist, erwartet.Hex))
            {
                DownloadPfade.Entfernen(Path.GetTempPath(), ziel);
                Scheitern("Die Prüfsumme stimmt nicht. Der Download wurde verworfen.");
                return;
            }
            _abbruch.Remove(karte.Eintrag.Id);
            laden.Dispose();
            laden = null;

            // Schritt 3: Installieren (stilles Setup, kein eigenes Fenster).
            karte.BeginneInstallation();
            posten.BeginneInstallation();
            var argumente = InstallBefehl.Argumente(
                karte.Befund.RegistryDa,
                Installation.Zielordner(_einstellungen.InstallationsOrt, karte.Eintrag.StandardOrdner));
            int? exitCode = null;
            try
            {
                using var zeit = CancellationTokenSource.CreateLinkedTokenSource(_leben.Token);
                zeit.CancelAfter(InstallerZeitgrenze);
                using var prozess = Process.Start(new ProcessStartInfo
                {
                    FileName = ziel,
                    Arguments = argumente,
                    UseShellExecute = true
                });
                if (prozess != null)
                {
                    await prozess.WaitForExitAsync(zeit.Token);
                    exitCode = prozess.ExitCode;
                }
                else
                {
                    // Ohne Prozess-Handle prüfen wir bis zu zwei Minuten lang, ob die Installation in der Registry auftaucht.
                    for (var i = 0; i < 120 && !InstallationLesen(karte.Eintrag).ExeDa; i++)
                        await Task.Delay(1000, zeit.Token);
                }
            }
            catch (OperationCanceledException) when (!_leben.IsCancellationRequested)
            {
                Scheitern("Das Setup hat nach 10 Minuten nicht geantwortet. Prüfe, ob noch ein Setup-Fenster offen ist, und versuche es erneut.");
                return;
            }
            await Task.Delay(400, _leben.Token);

            // Ergebnis immer neu aus der Registry und der exe lesen, nicht aus dem Fortschritt ableiten.
            var befund = InstallationLesen(karte.Eintrag);
            karte.SetzeBefund(befund);
            karte.BeendeLauf();
            Anwenden();
            // Erfolg nur, wenn der Installer sauber endete UND die erwartete Version installiert ist.
            var bewertung = InstallErgebnis.Bewerten(exitCode, befund.ExeDa, befund.Version, karte.Release?.Version);
            if (!bewertung.Erfolg)
                Scheitern(bewertung.Meldung);
            else
                posten.Fertig(befund.Version);
            AufraeumenNachInstallation(ziel);
        }
        catch (OperationCanceledException)
        {
            if (!_leben.IsCancellationRequested && IsLoaded)
            {
                if (!string.IsNullOrEmpty(ziel))
                    DownloadPfade.Entfernen(Path.GetTempPath(), ziel);
                karte.SetzeFehler("Download abgebrochen.");
                posten?.Abbrechen();
            }
        }
        catch (Exception ex)
        {
            if (IsLoaded)
                Scheitern("Das hat nicht geklappt: " + ex.Message);
        }
        finally
        {
            if (laden != null)
            {
                _abbruch.Remove(karte.Eintrag.Id);
                laden.Dispose();
            }
            tor.Release();
        }
    }

    /// <summary>Entfernt den eindeutigen Download-Ordner des Laufs (nur unter %TEMP%\LabSuite\downloads).</summary>
    private static void AufraeumenNachInstallation(string ziel)
    {
        try
        {
            if (!DownloadPfade.Entfernen(Path.GetTempPath(), ziel))
                return;
            var ordner = Path.GetDirectoryName(Path.GetFullPath(ziel));
            if (ordner != null && Directory.Exists(ordner) && !Directory.EnumerateFileSystemEntries(ordner).Any())
                Directory.Delete(ordner);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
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
        if (karte.Befund.Portable)
            return;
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

    /// <summary>Schmale Zeile mit den zuletzt geöffneten Anwendungen: ein Klick öffnet sie direkt.</summary>
    private void ZuletztZeichnen()
    {
        ZuletztKnoepfe.Children.Clear();
        foreach (var id in _einstellungen.Zuletzt ?? new List<string>())
        {
            var karte = Karten.FirstOrDefault(k => string.Equals(k.Eintrag.Id, id, StringComparison.OrdinalIgnoreCase));
            if (karte == null || !karte.OeffnenSichtbar)
                continue;
            var knopf = new Button
            {
                Content = karte.Eintrag.Name,
                Style = (Style)FindResource("LeiseKnopf"),
                MinWidth = 0,
                Height = 28,
                Padding = new Thickness(10, 0, 10, 0),
                Margin = new Thickness(0, 0, 6, 0),
                Tag = karte
            };
            System.Windows.Automation.AutomationProperties.SetName(knopf, karte.Eintrag.Name + " öffnen");
            knopf.Click += (_, _) => Oeffnen(karte);
            ZuletztKnoepfe.Children.Add(knopf);
        }
        ZuletztZeile.Visibility = ZuletztKnoepfe.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Oeffnen(LabKarte karte)
    {
        var exePfad = karte.Befund.ExePfad;
        var ordner = karte.Befund.Ordner;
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
        _einstellungen.ZuletztMerken(karte.Eintrag.Id);
        _einstellungen.Speichern(Einstellungen.DateiPfad());
        ZuletztZeichnen();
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

    private static void Prozess(string datei, string argumente)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = datei,
            Arguments = argumente ?? "",
            UseShellExecute = true
        });
    }

    private void PortableHinzufuegen(LabKarte karte)
    {
        var dialog = new OpenFileDialog
        {
            Title = karte.Eintrag.Name + " – " + karte.Eintrag.ExeName,
            Filter = karte.Eintrag.ExeName + "|" + karte.Eintrag.ExeName + "|Programme|*.exe",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
            return;
        if (!Installation.IstErwarteteExe(karte.Eintrag.ExeName, dialog.FileName, File.Exists))
        {
            Dialoge.Hinweis(this, "Portabler Ordner", "Erwartet wird die Datei " + karte.Eintrag.ExeName + ". Andere Dateien werden nicht übernommen.");
            return;
        }
        _einstellungen.SetzePortable(karte.Eintrag.Id, dialog.FileName);
        _einstellungen.Speichern(Einstellungen.DateiPfad());
        karte.SetzeBefund(InstallationLesen(karte.Eintrag));
        PortableAuffrischen();
        Anwenden();
        SetzeStatus("Portabler Pfad für " + karte.Eintrag.Name + " gespeichert. Dateien wurden nicht verändert.", false);
    }

    private void PortableEntfernen(LabKarte karte)
    {
        if (string.IsNullOrWhiteSpace(_einstellungen.PortablePfad(karte.Eintrag.Id)))
            return;
        var ja = Dialoge.Frage(
            this,
            "Portablen Pfad entfernen",
            "Der gespeicherte Pfad für " + karte.Eintrag.Name + " wird entfernt.\n\nDateien im Ordner bleiben unverändert.",
            "Pfad entfernen",
            "Abbrechen");
        if (!ja)
            return;
        _einstellungen.SetzePortable(karte.Eintrag.Id, null);
        _einstellungen.Speichern(Einstellungen.DateiPfad());
        karte.SetzeBefund(InstallationLesen(karte.Eintrag));
        PortableAuffrischen();
        Anwenden();
    }

    private void BrichtAb(LabKarte karte)
    {
        if (!karte.AbbrechenSichtbar)
            return;
        if (_abbruch.TryGetValue(karte.Eintrag.Id, out var cts))
            cts.Cancel();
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

    private InstallationsBefund InstallationLesen(LabEintrag eintrag)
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
            },
            _einstellungen?.PortablePfad(eintrag.Id));
    }

    private static string RegistryWert(string schluessel, string name)
    {
        using var key = Registry.CurrentUser.OpenSubKey(schluessel);
        return key?.GetValue(name) as string;
    }

    private void Anwenden()
    {
        Dispatcher.BeginInvoke(new Action(() => { if (ZuletztZeile != null) ZuletztZeichnen(); }), System.Windows.Threading.DispatcherPriority.Background);
        var suche = Suche?.Text ?? "";
        var filter = _ansicht switch
        {
            Ansicht.Installiert => AppAnsicht.Installiert,
            Ansicht.Updates => AppAnsicht.Updates,
            _ => AppAnsicht.Alle
        };
        Karten.Clear();
        if (AppsSichtbar)
        {
            foreach (var karte in _alle)
            {
                var update = karte.Zustand == LabZustand.UpdateVerfuegbar;
                if (Filter.Passt(karte.Eintrag.Name, karte.Eintrag.Beschreibung, karte.Eintrag.Kurz, karte.Eintrag.Kuerzel, karte.Befund.ExeDa, update, filter, suche))
                    Karten.Add(karte);
            }
        }
        _leerSichtbar = AppsSichtbar && Karten.Count == 0;
        _leerText = filter switch
        {
            AppAnsicht.Installiert => "Noch keine Anwendung installiert.",
            AppAnsicht.Updates => "Kein Update vorhanden.",
            _ => string.IsNullOrWhiteSpace(suche) ? "Keine Anwendung." : "Keine Anwendung passt zur Suche."
        };
        On(nameof(LeerSichtbar));
        On(nameof(LeerText));
        Zaehler();
    }

    private void Karte_Geaendert(object sender, PropertyChangedEventArgs e)
    {
        if (sender is not LabKarte karte)
            return;
        if (e.PropertyName == nameof(LabKarte.Zustand))
        {
            Zaehler();
            if (IsLoaded)
                Anwenden();
            SyncDownload(karte);
        }
        else if (e.PropertyName is nameof(LabKarte.FortschrittText) or nameof(LabKarte.GeschwindigkeitText) or nameof(LabKarte.ProzentText) or nameof(LabKarte.FehlerText) or nameof(LabKarte.AbbrechenSichtbar) or nameof(LabKarte.StatusText))
        {
            SyncDownload(karte);
        }
    }

    private DownloadPosten MerkeDownload(LabKarte karte)
    {
        DownloadPosten posten = null;
        foreach (var vorhanden in Downloads)
        {
            if (vorhanden.Id == karte.Eintrag.Id)
            {
                posten = vorhanden;
                break;
            }
        }
        if (posten == null)
        {
            posten = new DownloadPosten
            {
                Id = karte.Eintrag.Id,
                Name = karte.Eintrag.Name,
                Farbe = karte.FarbePinsel
            };
            posten.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(DownloadPosten.Beendet))
                    On(nameof(DownloadsErledigtSichtbar));
            };
            Downloads.Add(posten);
            On(nameof(DownloadsLeer));
        }
        else
        {
            posten.BeginneDownload();
        }
        Uebernehme(posten, karte);
        return posten;
    }

    /// <summary>Übernimmt nur den echten Downloadfortschritt. Alle späteren Schritte setzt InstallierenAsync selbst.</summary>
    private void SyncDownload(LabKarte karte)
    {
        foreach (var posten in Downloads)
        {
            if (posten.Id == karte.Eintrag.Id)
            {
                Uebernehme(posten, karte);
                return;
            }
        }
    }

    private static void Uebernehme(DownloadPosten posten, LabKarte karte)
    {
        if (posten.Phase != PostenPhase.Herunterladen || karte.Zustand != LabZustand.DownloadLaeuft)
            return;
        posten.SetzeDownload(karte.FortschrittText, karte.GeschwindigkeitText, karte.ProzentText, karte.FortschrittWert, karte.FortschrittUnbestimmt);
    }

    private void LadeEinstellungenFelder()
    {
        if (InstallOrt == null || _einstellungen == null)
            return;
        InstallOrt.Text = string.IsNullOrWhiteSpace(_einstellungen.InstallationsOrt) ? Einstellungen.StandardOrt() : _einstellungen.InstallationsOrt;
        UpdateStart.IsChecked = _einstellungen.UpdateBeimStart;
        PortableAuffrischen();
    }

    private void PortableAuffrischen()
    {
        PortableListe.Clear();
        if (_einstellungen?.PortablePfade == null)
            return;
        foreach (var paar in _einstellungen.PortablePfade)
        {
            var lab = Katalog.Alle.FirstOrDefault(eintrag => string.Equals(eintrag.Id, paar.Key, StringComparison.OrdinalIgnoreCase));
            PortableListe.Add((lab?.Name ?? paar.Key) + ": " + paar.Value);
        }
    }

    private void Zaehler()
    {
        On(nameof(AnzahlAlle));
        On(nameof(AnzahlInstalliert));
        On(nameof(AnzahlUpdates));
        On(nameof(Untertitel));
        On(nameof(FussZeile));
        On(nameof(AlleAktualisierenAktiv));
    }

    private void MeldeAnsicht()
    {
        On(nameof(Ueberschrift));
        On(nameof(AppsSichtbar));
        On(nameof(LernstandSichtbar));
        On(nameof(DownloadsSichtbar));
        On(nameof(EinstellungenSichtbar));
    }

    private void SetzeStatus(string text, bool arbeit, bool fehler = false)
    {
        _statusZeile = string.IsNullOrWhiteSpace(text) ? "Bereit" : text;
        _statusPunkt = fehler ? PunktFehler : arbeit ? PunktArbeit : PunktBereit;
        On(nameof(StatusZeile));
        On(nameof(StatusPunkt));
    }

    private void On([CallerMemberName] string name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private static Brush Frost(Color farbe)
    {
        var pinsel = new SolidColorBrush(farbe);
        pinsel.Freeze();
        return pinsel;
    }

    private static KartenFlaeche FindeRaster(DependencyObject wurzel)
    {
        if (wurzel == null)
            return null;
        var anzahl = VisualTreeHelper.GetChildrenCount(wurzel);
        for (var i = 0; i < anzahl; i++)
        {
            var kind = VisualTreeHelper.GetChild(wurzel, i);
            if (kind is KartenFlaeche raster)
                return raster;
            var tiefer = FindeRaster(kind);
            if (tiefer != null)
                return tiefer;
        }
        return null;
    }

    public async Task SuiteAktualisierenAsync()
    {
        var release = _suiteRelease;
        if (!SuiteUpdateAktiv || _alle.Any(k => k.Beschaeftigt) || release == null || string.IsNullOrEmpty(release.SetupUrl))
            return;

        _suiteAktualisiert = true;
        On(nameof(SuiteUpdateAktiv));
        On(nameof(AlleAktualisierenAktiv));
        PruefenKnopf.IsEnabled = false;
        string temp = null;
        string ziel = null;
        var gestartet = false;
        try
        {
            if (!Dialoge.Frage(this, "DEV Suite aktualisieren", "Die DEV Suite wird geschlossen und aktualisiert.\n\nDie Lernstände der Lernprogramme bleiben erhalten.", "Aktualisieren", "Abbrechen"))
                return;
            var eintrag = Produkt.Suite;
            var befund = InstallationLesen(eintrag);
            SetzeStatus("Die DEV Suite wird heruntergeladen …", true);
            string sidecar = null;
            if (!string.IsNullOrEmpty(release.ShaUrl))
                sidecar = await _github.Text(release.ShaUrl, _leben.Token);
            var erwartet = HashPruefung.Erwarten(release.Digest, sidecar);
            if (!erwartet.Vorhanden)
            {
                SetzeStatus(erwartet.Konflikt ? "Die Prüfsummen der DEV Suite widersprechen sich." : "Für die DEV Suite fehlt die Prüfsumme.", false, true);
                return;
            }
            temp = Path.GetTempPath();
            ziel = DownloadPfade.DateiEindeutig(temp, "labsuite", eintrag.SetupName, DownloadPfade.NeuerLauf());
            await DateiDownload.Laden(_http, release.SetupUrl, ziel, null, _leben.Token);
            if (!HashPruefung.Gleich(HashPruefung.Sha256Datei(ziel), erwartet.Hex))
            {
                SetzeStatus("Die Prüfsumme der DEV Suite stimmt nicht. Der Download wurde verworfen.", false, true);
                return;
            }
            var ordner = Installation.Zielordner(_einstellungen.InstallationsOrt, eintrag.StandardOrdner);
            var argumente = InstallBefehl.Argumente(befund.RegistryDa, ordner);
            var exe = string.IsNullOrWhiteSpace(befund.ExePfad) ? Path.Combine(ordner, eintrag.ExeName) : befund.ExePfad;
            if (!SuiteUpdateStart.PfadeTragbar(ziel, exe, argumente))
            {
                SetzeStatus("Der Update-Pfad ist ungültig.", false, true);
                return;
            }
            var skript = SuiteUpdateStart.SchreibeSkript(Path.Combine(temp, "LabSuite"));
            var start = SuiteUpdateStart.Prozess(skript, Environment.ProcessId, ziel, argumente, exe, release.Version);
            using var prozess = Process.Start(start);
            if (prozess == null)
            {
                SetzeStatus("Das Update konnte nicht gestartet werden.", false, true);
                return;
            }
            gestartet = true;
            Application.Current.Shutdown();
        }
        catch (OperationCanceledException) when (_leben.IsCancellationRequested)
        {
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException or Win32Exception)
        {
            if (!_leben.IsCancellationRequested)
                SetzeStatus("Die DEV Suite konnte nicht aktualisiert werden: " + ex.Message, false, true);
        }
        finally
        {
            if (!gestartet)
            {
                DownloadPfade.Entfernen(temp, ziel);
                _suiteAktualisiert = false;
                On(nameof(SuiteUpdateAktiv));
                if (IsLoaded && !_leben.IsCancellationRequested)
                {
                    PruefenKnopf.IsEnabled = true;
                    On(nameof(AlleAktualisierenAktiv));
                }
            }
        }
    }
}
