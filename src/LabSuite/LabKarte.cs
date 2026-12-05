using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LabSuite;

public sealed class LabKarte : INotifyPropertyChanged
{
    private readonly string _davor;
    private readonly string _wort;
    private readonly string _danach;
    private LabZustand _zustand = LabZustand.NichtInstalliert;
    private string _installierteVersion;
    private string _verfuegbareVersion;
    private string _statusText = "Nicht installiert";
    private string _aktionText = "Installieren";
    private bool _aktionMoeglich;
    private string _versionsText = "Installiert: —";
    private string _fortschrittText = "";
    private bool _fortschrittSichtbar;
    private double _fortschrittWert;
    private bool _fortschrittUnbestimmt = true;
    private string _fehlerText = "";
    private bool _fehlerSichtbar;
    private string _phase = "";

    public LabKarte(LabEintrag eintrag)
    {
        Eintrag = eintrag;
        Farbe = (Color)ColorConverter.ConvertFromString(eintrag.Farbe);
        var pinsel = new SolidColorBrush(Farbe);
        pinsel.Freeze();
        FarbePinsel = pinsel;
        var teile = TextTeilen.Farbwort(eintrag.Beschreibung, eintrag.Farbwort);
        _davor = teile.Davor;
        _wort = teile.Wort;
        _danach = teile.Danach;
        Titel = Bild(eintrag.TitelDatei);
        Icon = Bild(eintrag.IconDatei);
        OverlaySichtbar = !eintrag.TitelIstKachel;
        Anzeige();
    }

    public event PropertyChangedEventHandler PropertyChanged;

    public LabEintrag Eintrag { get; }
    public InstallationsBefund Befund { get; private set; } = new InstallationsBefund();
    public ReleaseInfo Release { get; private set; }
    public Color Farbe { get; }
    public Brush FarbePinsel { get; }
    public ImageSource Titel { get; }
    public ImageSource Icon { get; }
    public bool OverlaySichtbar { get; }
    public string Davor => _davor;
    public string Wort => _wort;
    public string Danach => _danach;
    public LabZustand Zustand => _zustand;
    public string InstallierteVersion => _installierteVersion;
    public string VerfuegbareVersion => _verfuegbareVersion;
    public string StatusText => _statusText;
    public string AktionText => _aktionText;
    public bool AktionMoeglich => _aktionMoeglich;
    public string VersionsText => _versionsText;
    public string FortschrittText => _fortschrittText;
    public bool FortschrittSichtbar => _fortschrittSichtbar;
    public double FortschrittWert => _fortschrittWert;
    public bool FortschrittUnbestimmt => _fortschrittUnbestimmt;
    public string FehlerText => _fehlerText;
    public bool FehlerSichtbar => _fehlerSichtbar;
    public bool Beschaeftigt => _zustand == LabZustand.DownloadLaeuft;

    public void SetzeBefund(InstallationsBefund befund)
    {
        Befund = befund ?? new InstallationsBefund();
        _installierteVersion = Befund.ExeDa ? Befund.Version : null;
        if (_zustand == LabZustand.DownloadLaeuft)
            return;
        ZustandNeu();
    }

    public void BeendeLauf()
    {
        _phase = "";
        if (_zustand == LabZustand.DownloadLaeuft)
            _zustand = LabZustand.NichtInstalliert;
        ZustandNeu();
    }

    public void SetzeRelease(ReleaseInfo release)
    {
        Release = release;
        if (release == null)
        {
            _verfuegbareVersion = null;
        }
        else if (!string.IsNullOrEmpty(release.Fehler))
        {
            _fehlerText = release.Fehler;
            _verfuegbareVersion = null;
        }
        else if (!release.Veroeffentlicht)
        {
            _fehlerText = "";
            _verfuegbareVersion = null;
        }
        else
        {
            _fehlerText = "";
            _verfuegbareVersion = release.Version;
        }
        ZustandNeu();
    }

    public void BeginneDownload()
    {
        _phase = "download";
        _fehlerText = "";
        _fortschrittText = "Wird vorbereitet";
        _fortschrittWert = 0;
        _fortschrittUnbestimmt = true;
        _zustand = LabZustand.DownloadLaeuft;
        Anzeige();
    }

    public void SetzeFortschritt(long bisher, long gesamt)
    {
        _phase = "download";
        _fortschrittText = GroessenText.Fortschritt(bisher, gesamt);
        if (gesamt > 0)
        {
            _fortschrittUnbestimmt = false;
            _fortschrittWert = Math.Min(100, bisher * 100d / gesamt);
        }
        else
        {
            _fortschrittUnbestimmt = true;
        }
        Anzeige();
    }

    public void BeginneInstallation()
    {
        _phase = "install";
        _fortschrittText = "Wird installiert. Der Lernstand bleibt erhalten.";
        _fortschrittUnbestimmt = true;
        _fortschrittWert = 100;
        _zustand = LabZustand.DownloadLaeuft;
        Anzeige();
    }

    public void SetzeFehler(string text)
    {
        _phase = "";
        _fehlerText = text;
        _zustand = LabZustand.Fehler;
        Anzeige();
    }

    public void ZustandNeu()
    {
        if (_zustand == LabZustand.DownloadLaeuft)
            return;
        var release = Release;
        var fehler = release != null && !string.IsNullOrEmpty(release.Fehler);
        var veroeffentlicht = release == null || (release.Veroeffentlicht && string.IsNullOrEmpty(release.Fehler));
        if (fehler && Befund.ExeDa)
            _zustand = LabZustand.Installiert;
        else if (fehler)
            _zustand = LabZustand.Fehler;
        else
            _zustand = StatusLogik.Bewerten(veroeffentlicht, Befund.ExeDa, _installierteVersion, _verfuegbareVersion, false, false);
        Anzeige();
    }

    private void Anzeige()
    {
        _fortschrittSichtbar = _zustand == LabZustand.DownloadLaeuft;
        _fehlerSichtbar = !string.IsNullOrEmpty(_fehlerText) && _zustand != LabZustand.DownloadLaeuft;
        switch (_zustand)
        {
            case LabZustand.Installiert:
                _statusText = "Installiert";
                _aktionText = "Öffnen";
                _aktionMoeglich = true;
                break;
            case LabZustand.UpdateVerfuegbar:
                _statusText = "Update verfügbar";
                _aktionText = "Aktualisieren";
                _aktionMoeglich = true;
                break;
            case LabZustand.DownloadLaeuft:
                _statusText = _phase == "install" ? "Wird installiert" : "Download läuft";
                _aktionText = _statusText;
                _aktionMoeglich = false;
                break;
            case LabZustand.Fehler:
                _statusText = "Fehler";
                _aktionText = Befund.ExeDa ? "Aktualisieren" : "Installieren";
                _aktionMoeglich = Release != null && !string.IsNullOrEmpty(Release.SetupUrl);
                break;
            case LabZustand.NochNichtVeroeffentlicht:
                _statusText = "Noch nicht veröffentlicht";
                _aktionText = "Installieren";
                _aktionMoeglich = false;
                break;
            default:
                _statusText = "Nicht installiert";
                _aktionText = "Installieren";
                _aktionMoeglich = Release != null && !string.IsNullOrEmpty(Release.SetupUrl);
                break;
        }
        _versionsText = Versionszeile();
        On(nameof(StatusText));
        On(nameof(AktionText));
        On(nameof(AktionMoeglich));
        On(nameof(VersionsText));
        On(nameof(FortschrittText));
        On(nameof(FortschrittSichtbar));
        On(nameof(FortschrittWert));
        On(nameof(FortschrittUnbestimmt));
        On(nameof(FehlerText));
        On(nameof(FehlerSichtbar));
        On(nameof(Zustand));
    }

    private string Versionszeile()
    {
        var installiert = string.IsNullOrWhiteSpace(_installierteVersion) ? "—" : _installierteVersion;
        string verfuegbar;
        if (Release == null)
            verfuegbar = "wird geprüft";
        else if (!string.IsNullOrWhiteSpace(_verfuegbareVersion))
            verfuegbar = _verfuegbareVersion;
        else if (Release.Veroeffentlicht == false && string.IsNullOrEmpty(Release.Fehler))
            verfuegbar = "noch keine";
        else
            verfuegbar = "unbekannt";
        return "Installiert: " + installiert + "   ·   Verfügbar: " + verfuegbar;
    }

    private static ImageSource Bild(string datei)
    {
        var bild = new BitmapImage();
        bild.BeginInit();
        bild.UriSource = new Uri("pack://application:,,,/Ressourcen/" + datei, UriKind.Absolute);
        bild.CacheOption = BitmapCacheOption.OnLoad;
        bild.EndInit();
        bild.Freeze();
        return bild;
    }

    private void On([CallerMemberName] string name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
