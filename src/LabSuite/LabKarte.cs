using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LabSuite;

public sealed class LabKarte : INotifyPropertyChanged
{
    private static readonly Brush GutPunkt = Frost(Color.FromRgb(0x3F, 0xCB, 0x6E));
    private static readonly Brush GutText = Frost(Color.FromRgb(0x91, 0xDB, 0xAA));
    private static readonly Brush UpdatePunkt = Frost(Color.FromRgb(0xC0, 0x84, 0xFC));
    private static readonly Brush UpdateText = Frost(Color.FromRgb(0xD8, 0xB4, 0xFE));
    private static readonly Brush FehlerPunkt = Frost(Color.FromRgb(0xF0, 0x71, 0x78));
    private static readonly Brush FehlerTextPinsel = Frost(Color.FromRgb(0xFF, 0xB4, 0xB8));
    private static readonly Brush NeutralPunkt = Frost(Color.FromRgb(0x7D, 0x7D, 0x90));
    private static readonly Brush NeutralText = Frost(Color.FromRgb(0xB8, 0xB8, 0xC5));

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
        KartenGrund = KartenVerlauf(eintrag.Id);
        KartenRand = Rand(eintrag.Id);
        TitelGrund = TitelFlaeche(eintrag.Id);
        TitelLinie = TitelKante(eintrag.Id);
        NameFarbe = NamePinsel(eintrag.Id);
        Titelbild = LadeBild(eintrag.TitelDatei, 0);
        Anzeige();
    }

    public event PropertyChangedEventHandler PropertyChanged;

    public LabEintrag Eintrag { get; }
    public InstallationsBefund Befund { get; private set; } = new InstallationsBefund();
    public ReleaseInfo Release { get; private set; }
    public Color Farbe { get; }
    public Brush FarbePinsel { get; }
    public Brush KartenGrund { get; }
    public Brush KartenRand { get; }
    public Brush TitelGrund { get; }
    public Brush TitelLinie { get; }
    public Brush NameFarbe { get; }
    public ImageSource Titelbild { get; }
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
        // Reste des Laufs löschen, damit kein alter Text wie „Wird installiert“ an einer fertigen Karte hängen bleibt.
        _fortschrittText = "";
        _fortschrittWert = 0;
        _fortschrittUnbestimmt = true;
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

    public void BeginnePruefung()
    {
        _phase = DownloadRegeln.PhasePruefung;
        _fortschrittText = "Die Datei wird geprüft";
        _fortschrittUnbestimmt = true;
        _geschwindigkeit = "";
        SetzeZustand(LabZustand.DownloadLaeuft);
        Anzeige();
    }

    public void BeginneInstallation()
    {
        _phase = DownloadRegeln.PhaseInstallation;
        _fortschrittText = "Wird installiert. Der Lernstand bleibt erhalten.";
        _fortschrittUnbestimmt = true;
        _fortschrittWert = 0;
        _geschwindigkeit = "";
        SetzeZustand(LabZustand.DownloadLaeuft);
        Anzeige();
    }

    public void SetzeFehler(string text)
    {
        _phase = "";
        _geschwindigkeit = "";
        _fortschrittText = "";
        _fortschrittWert = 0;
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
                _statusText = _phase == DownloadRegeln.PhaseInstallation ? "Wird installiert" : _phase == DownloadRegeln.PhasePruefung ? "Wird geprüft" : "Download";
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
            return _phase == DownloadRegeln.PhaseInstallation ? "Installation läuft" : _phase == DownloadRegeln.PhasePruefung ? "Prüfung läuft" : "Download läuft";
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

    private static Brush KartenVerlauf(string id)
    {
        var (oben, mitte, unten) = id switch
        {
            "jslab" => ("#1C1C16", "#161614", "#141414"),
            "pythonlab" => ("#141A26", "#0E121B", "#090B10"),
            "csharplab" => ("#141C16", "#0E1511", "#0B0F0C"),
            _ => ("#121A24", "#0E141C", "#0A1016")
        };
        var pinsel = new LinearGradientBrush
        {
            StartPoint = new Point(0.12, 0),
            EndPoint = new Point(0.88, 1)
        };
        pinsel.GradientStops.Add(new GradientStop(Hex(oben), 0));
        pinsel.GradientStops.Add(new GradientStop(Hex(mitte), 0.48));
        pinsel.GradientStops.Add(new GradientStop(Hex(unten), 1));
        pinsel.Freeze();
        return pinsel;
    }

    private static Brush Rand(string id)
    {
        var hex = id switch
        {
            "jslab" => "#F7DF1E",
            "pythonlab" => "#FFD43B",
            "csharplab" => "#3FCB6E",
            _ => "#3AA0FF"
        };
        return Frost(MitAlpha(Hex(hex), 0x66));
    }

    private static Brush TitelFlaeche(string id)
    {
        var hex = id switch
        {
            "jslab" => "#141414",
            "pythonlab" => "#090B10",
            "csharplab" => "#0B0F0C",
            _ => "#0A1016"
        };
        return Frost(Hex(hex));
    }

    private static Brush TitelKante(string id)
    {
        var hex = id switch
        {
            "jslab" => "#C8C4B0",
            "pythonlab" => "#4B8BBE",
            "csharplab" => "#2A8A4C",
            _ => "#3AA0FF"
        };
        return Frost(MitAlpha(Hex(hex), 0x66));
    }

    private static Brush NamePinsel(string id)
    {
        var hex = id switch
        {
            "jslab" => "#FFE56A",
            "pythonlab" => "#FFE073",
            "csharplab" => "#ABDFBD",
            _ => "#C5E4FF"
        };
        return Frost(Hex(hex));
    }

    private static ImageSource LadeBild(string datei, int pixelBreite)
    {
        if (string.IsNullOrWhiteSpace(datei))
            return null;
        try
        {
            var bild = new BitmapImage();
            bild.BeginInit();
            bild.UriSource = new Uri("pack://application:,,,/Ressourcen/" + datei, UriKind.Absolute);
            bild.CacheOption = BitmapCacheOption.OnLoad;
            if (pixelBreite > 0)
                bild.DecodePixelWidth = pixelBreite;
            bild.EndInit();
            if (bild.CanFreeze)
                bild.Freeze();
            return bild;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    private static Color Hex(string text) => (Color)ColorConverter.ConvertFromString(text);

    private static Color MitAlpha(Color farbe, byte alpha) => Color.FromArgb(alpha, farbe.R, farbe.G, farbe.B);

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
