using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;

namespace LabSuite;

public sealed class CodeTeilAnzeige
{
    public string Text { get; init; }
    public Brush Vordergrund { get; init; }
}

public sealed class CodeZeileAnzeige
{
    public IReadOnlyList<CodeTeilAnzeige> Teile { get; init; } = Array.Empty<CodeTeilAnzeige>();
}

public sealed class LabKarte : INotifyPropertyChanged
{
    private static readonly Brush TextPinsel = Frost(Color.FromRgb(0xD4, 0xD4, 0xDE));
    private static readonly Brush StringPinsel = Frost(Color.FromRgb(0xA5, 0xC5, 0xA5));
    private static readonly Brush GutPunkt = Frost(Color.FromRgb(0x3F, 0xCB, 0x6E));
    private static readonly Brush GutText = Frost(Color.FromRgb(0x91, 0xDB, 0xAA));
    private static readonly Brush UpdatePunkt = Frost(Color.FromRgb(0xC0, 0x84, 0xFC));
    private static readonly Brush UpdateText = Frost(Color.FromRgb(0xD8, 0xB4, 0xFE));
    private static readonly Brush FehlerPunkt = Frost(Color.FromRgb(0xF0, 0x71, 0x78));
    private static readonly Brush FehlerTextPinsel = Frost(Color.FromRgb(0xFF, 0xB4, 0xB8));
    private static readonly Brush NeutralPunkt = Frost(Color.FromRgb(0x7D, 0x7D, 0x90));
    private static readonly Brush NeutralText = Frost(Color.FromRgb(0xB8, 0xB8, 0xC5));

    private readonly string _davor;
    private readonly string _wort;
    private readonly string _danach;
    private LabZustand _zustand = LabZustand.NichtInstalliert;
    private string _installierteVersion;
    private string _verfuegbareVersion;
    private string _statusText = "Nicht installiert";
    private string _aktionText = "Installieren";
    private string _installierenText = "Installieren";
    private bool _aktionMoeglich;
    private string _versionsText = "Installiert: —";
    private string _infoText = "Noch nicht installiert";
    private string _fortschrittText = "";
    private bool _fortschrittSichtbar;
    private double _fortschrittWert;
    private bool _fortschrittUnbestimmt = true;
    private string _fehlerText = "";
    private bool _fehlerSichtbar;
    private string _phase = "";
    private string _geschwindigkeit = "";
    private long _tempoStand;
    private DateTime _tempoZeit;
    private bool _oeffnenSichtbar;
    private bool _aktualisierenSichtbar;
    private bool _installierenSichtbar = true;
    private bool _installierenAktiv;
    private bool _abbrechenSichtbar;
    private bool _erneutSichtbar;
    private Brush _statusPunkt = NeutralPunkt;
    private Brush _statusSchrift = NeutralText;

    public LabKarte(LabEintrag eintrag)
    {
        Eintrag = eintrag;
        Farbe = (Color)ColorConverter.ConvertFromString(eintrag.Farbe);
        var pinsel = new SolidColorBrush(Farbe);
        pinsel.Freeze();
        FarbePinsel = pinsel;
        var rand = Color.FromArgb(0x55, Farbe.R, Farbe.G, Farbe.B);
        var randPinsel = new SolidColorBrush(rand);
        randPinsel.Freeze();
        CodeRand = randPinsel;
        ArtHintergrund = Verlauf(Farbe);
        var teile = TextTeilen.Farbwort(eintrag.Beschreibung, eintrag.Farbwort);
        _davor = teile.Davor;
        _wort = teile.Wort;
        _danach = teile.Danach;
        CodeZeilen = BaueCode(eintrag.Code, FarbePinsel);
        Anzeige();
    }

    public event PropertyChangedEventHandler PropertyChanged;

    public LabEintrag Eintrag { get; }
    public InstallationsBefund Befund { get; private set; } = new InstallationsBefund();
    public ReleaseInfo Release { get; private set; }
    public Color Farbe { get; }
    public Brush FarbePinsel { get; }
    public Brush CodeRand { get; }
    public Brush ArtHintergrund { get; }
    public IReadOnlyList<CodeZeileAnzeige> CodeZeilen { get; }
    public string Davor => _davor;
    public string Wort => _wort;
    public string Danach => _danach;
    public LabZustand Zustand => _zustand;
    public string InstallierteVersion => _installierteVersion;
    public string VerfuegbareVersion => _verfuegbareVersion;
    public string StatusText => _statusText;
    public string AktionText => _aktionText;
    public string InstallierenText => _installierenText;
    public bool AktionMoeglich => _aktionMoeglich;
    public string VersionsText => _versionsText;
    public string InfoText => _infoText;
    public string FortschrittText => _fortschrittText;
    public bool FortschrittSichtbar => _fortschrittSichtbar;
    public double FortschrittWert => _fortschrittWert;
    public bool FortschrittUnbestimmt => _fortschrittUnbestimmt;
    public string FehlerText => _fehlerText;
    public bool FehlerSichtbar => _fehlerSichtbar;
    public bool Beschaeftigt => _zustand == LabZustand.DownloadLaeuft;
    public bool OeffnenSichtbar => _oeffnenSichtbar;
    public bool AktualisierenSichtbar => _aktualisierenSichtbar;
    public bool InstallierenSichtbar => _installierenSichtbar;
    public bool InstallierenAktiv => _installierenAktiv;
    public bool AbbrechenSichtbar => _abbrechenSichtbar;
    public bool ErneutSichtbar => _erneutSichtbar;
    public string GeschwindigkeitText => _geschwindigkeit;
    public string ProzentText => _fortschrittUnbestimmt || _zustand != LabZustand.DownloadLaeuft
        ? ""
        : Math.Round(_fortschrittWert).ToString("0") + " %";
    public Brush StatusPunkt => _statusPunkt;
    public Brush StatusSchrift => _statusSchrift;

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
        _geschwindigkeit = "";
        if (_zustand == LabZustand.DownloadLaeuft)
            SetzeZustand(LabZustand.NichtInstalliert);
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
        _phase = DownloadRegeln.PhaseDownload;
        _fehlerText = "";
        _fortschrittText = "Wird vorbereitet";
        _fortschrittWert = 0;
        _fortschrittUnbestimmt = true;
        _geschwindigkeit = "";
        _tempoStand = 0;
        _tempoZeit = DateTime.UtcNow;
        SetzeZustand(LabZustand.DownloadLaeuft);
        Anzeige();
    }

    public void SetzeFortschritt(long bisher, long gesamt)
    {
        _phase = DownloadRegeln.PhaseDownload;
        var jetzt = DateTime.UtcNow;
        var sekunden = (jetzt - _tempoZeit).TotalSeconds;
        var tempo = DownloadTempo.Text(_tempoStand, bisher, sekunden);
        if (tempo != null)
        {
            _geschwindigkeit = tempo;
            _tempoStand = bisher;
            _tempoZeit = jetzt;
        }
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
        _phase = DownloadRegeln.PhaseInstallation;
        _fortschrittText = "Wird installiert. Der Lernstand bleibt erhalten.";
        _fortschrittUnbestimmt = true;
        _fortschrittWert = 100;
        _geschwindigkeit = "";
        SetzeZustand(LabZustand.DownloadLaeuft);
        Anzeige();
    }

    public void SetzeFehler(string text)
    {
        _phase = "";
        _geschwindigkeit = "";
        _fehlerText = text;
        SetzeZustand(LabZustand.Fehler);
        Anzeige();
    }

    public void ZustandNeu()
    {
        if (_zustand == LabZustand.DownloadLaeuft)
            return;
        var release = Release;
        var fehler = release != null && !string.IsNullOrEmpty(release.Fehler);
        var veroeffentlicht = release == null || (release.Veroeffentlicht && string.IsNullOrEmpty(release.Fehler));
        LabZustand neu;
        if (fehler && Befund.ExeDa)
            neu = LabZustand.Installiert;
        else if (fehler)
            neu = LabZustand.Fehler;
        else
            neu = StatusLogik.Bewerten(veroeffentlicht, Befund.ExeDa, _installierteVersion, _verfuegbareVersion, false, false);
        SetzeZustand(neu);
        Anzeige();
    }

    private void Anzeige()
    {
        _fortschrittSichtbar = _zustand == LabZustand.DownloadLaeuft;
        _fehlerSichtbar = !string.IsNullOrEmpty(_fehlerText) && _zustand != LabZustand.DownloadLaeuft;
        _oeffnenSichtbar = false;
        _aktualisierenSichtbar = false;
        _installierenSichtbar = false;
        _installierenAktiv = false;
        _abbrechenSichtbar = false;
        _erneutSichtbar = false;
        _installierenText = "Installieren";
        switch (_zustand)
        {
            case LabZustand.Installiert:
                _statusText = AktuellBekannt() ? "Aktuell" : "Installiert";
                _aktionText = "Öffnen";
                _aktionMoeglich = true;
                _oeffnenSichtbar = true;
                _erneutSichtbar = !string.IsNullOrEmpty(_fehlerText);
                _statusPunkt = AktuellBekannt() ? GutPunkt : NeutralPunkt;
                _statusSchrift = AktuellBekannt() ? GutText : NeutralText;
                break;
            case LabZustand.UpdateVerfuegbar:
                _statusText = "Update";
                _aktionText = "Aktualisieren";
                _aktionMoeglich = true;
                _oeffnenSichtbar = true;
                _aktualisierenSichtbar = true;
                _statusPunkt = UpdatePunkt;
                _statusSchrift = UpdateText;
                break;
            case LabZustand.DownloadLaeuft:
                _statusText = _phase == DownloadRegeln.PhaseInstallation ? "Wird installiert" : "Download";
                _aktionText = _statusText;
                _aktionMoeglich = false;
                _oeffnenSichtbar = Befund.ExeDa && _phase == DownloadRegeln.PhaseDownload;
                _abbrechenSichtbar = DownloadRegeln.DarfAbbrechen(_phase);
                _statusPunkt = UpdatePunkt;
                _statusSchrift = UpdateText;
                break;
            case LabZustand.Fehler:
                _statusText = "Fehler";
                _aktionText = "Wiederholen";
                _installierenText = "Wiederholen";
                _installierenSichtbar = true;
                _installierenAktiv = true;
                _aktionMoeglich = true;
                _oeffnenSichtbar = Befund.ExeDa;
                _statusPunkt = FehlerPunkt;
                _statusSchrift = FehlerTextPinsel;
                break;
            case LabZustand.NochNichtVeroeffentlicht:
                _statusText = "Nicht verfügbar";
                _aktionText = "Installieren";
                _installierenText = "Installieren";
                _installierenSichtbar = true;
                _installierenAktiv = false;
                _aktionMoeglich = false;
                _statusPunkt = NeutralPunkt;
                _statusSchrift = NeutralText;
                break;
            default:
                _statusText = "Verfügbar";
                _aktionText = "Installieren";
                _installierenText = "Installieren";
                _installierenSichtbar = true;
                _installierenAktiv = true;
                _aktionMoeglich = true;
                _statusPunkt = NeutralPunkt;
                _statusSchrift = NeutralText;
                break;
        }
        _versionsText = Versionszeile();
        _infoText = Infozeile();
        On(nameof(StatusText));
        On(nameof(AktionText));
        On(nameof(InstallierenText));
        On(nameof(AktionMoeglich));
        On(nameof(VersionsText));
        On(nameof(InfoText));
        On(nameof(FortschrittText));
        On(nameof(FortschrittSichtbar));
        On(nameof(FortschrittWert));
        On(nameof(FortschrittUnbestimmt));
        On(nameof(FehlerText));
        On(nameof(FehlerSichtbar));
        On(nameof(OeffnenSichtbar));
        On(nameof(AktualisierenSichtbar));
        On(nameof(InstallierenSichtbar));
        On(nameof(InstallierenAktiv));
        On(nameof(AbbrechenSichtbar));
        On(nameof(ErneutSichtbar));
        On(nameof(GeschwindigkeitText));
        On(nameof(ProzentText));
        On(nameof(StatusPunkt));
        On(nameof(StatusSchrift));
    }

    private bool AktuellBekannt()
    {
        return Release != null
            && string.IsNullOrEmpty(Release.Fehler)
            && Release.Veroeffentlicht
            && !string.IsNullOrWhiteSpace(_verfuegbareVersion)
            && !Versionen.IstNeuer(_verfuegbareVersion, _installierteVersion);
    }

    private string Infozeile()
    {
        if (Befund.Portable && Befund.ExeDa && _zustand == LabZustand.UpdateVerfuegbar)
            return "Portabel · Neue Version verfügbar";
        if (Befund.Portable && Befund.ExeDa)
            return string.IsNullOrWhiteSpace(_installierteVersion)
                ? "Portabel · nicht von der Suite installiert"
                : "Portabel · Version " + _installierteVersion;
        if (_zustand == LabZustand.UpdateVerfuegbar)
            return "Installiert · Neue Version verfügbar";
        if (Befund.ExeDa)
            return string.IsNullOrWhiteSpace(_installierteVersion) ? "Installiert" : "Installiert · Version " + _installierteVersion;
        if (_zustand == LabZustand.NochNichtVeroeffentlicht)
            return "Noch kein Release";
        if (_zustand == LabZustand.Fehler)
            return "Prüfung oder Download fehlgeschlagen";
        if (_zustand == LabZustand.DownloadLaeuft)
            return _phase == DownloadRegeln.PhaseInstallation ? "Installation läuft" : "Download läuft";
        return "Noch nicht installiert";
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
        var art = Befund.Portable ? "Portabel: " : "Installiert: ";
        return art + installiert + "   ·   Verfügbar: " + verfuegbar;
    }

    private void SetzeZustand(LabZustand wert)
    {
        if (_zustand == wert)
            return;
        _zustand = wert;
        On(nameof(Zustand));
        On(nameof(Beschaeftigt));
    }

    private static IReadOnlyList<CodeZeileAnzeige> BaueCode(IReadOnlyList<CodeZeile> zeilen, Brush akzent)
    {
        if (zeilen == null || zeilen.Count == 0)
            return Array.Empty<CodeZeileAnzeige>();
        var liste = new List<CodeZeileAnzeige>(zeilen.Count);
        foreach (var zeile in zeilen)
        {
            var teile = new List<CodeTeilAnzeige>();
            if (zeile.Teile != null)
            {
                foreach (var teil in zeile.Teile)
                {
                    Brush farbe = TextPinsel;
                    if (teil.Art == "kw")
                        farbe = akzent;
                    else if (teil.Art == "str")
                        farbe = StringPinsel;
                    teile.Add(new CodeTeilAnzeige { Text = teil.Text ?? "", Vordergrund = farbe });
                }
            }
            liste.Add(new CodeZeileAnzeige { Teile = teile });
        }
        return liste;
    }

    private static Brush Verlauf(Color farbe)
    {
        var pinsel = new RadialGradientBrush
        {
            GradientOrigin = new Point(0.92, 0.08),
            Center = new Point(0.92, 0.08),
            RadiusX = 0.85,
            RadiusY = 1
        };
        pinsel.GradientStops.Add(new GradientStop(Color.FromArgb(0x28, farbe.R, farbe.G, farbe.B), 0));
        pinsel.GradientStops.Add(new GradientStop(Color.FromRgb(0x13, 0x13, 0x1D), 0.75));
        pinsel.Freeze();
        return pinsel;
    }

    private static Brush Frost(Color farbe)
    {
        var pinsel = new SolidColorBrush(farbe);
        pinsel.Freeze();
        return pinsel;
    }

    private void On([CallerMemberName] string name = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
