using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace LabSuite;

public enum PostenPhase
{
    Herunterladen,
    Pruefen,
    Installieren,
    Fertig,
    Fehler,
    Abgebrochen
}

public enum SchrittZustand
{
    Offen,
    Aktiv,
    Erledigt,
    Fehler
}

/// <summary>Ein Schritt der Anzeige: Herunterladen, Prüfen, Installieren, Fertig.</summary>
public sealed class SchrittAnzeige : INotifyPropertyChanged
{
    private static readonly Brush Grau = Frost(0x7D, 0x7D, 0x90);
    private static readonly Brush GrauText = Frost(0x8E, 0x8E, 0xA0);
    private static readonly Brush Violett = Frost(0xC0, 0x84, 0xFC);
    private static readonly Brush VioletText = Frost(0xE9, 0xD5, 0xFF);
    private static readonly Brush Gruen = Frost(0x3F, 0xCB, 0x6E);
    private static readonly Brush GruenText = Frost(0x91, 0xDB, 0xAA);
    private static readonly Brush Rot = Frost(0xF0, 0x71, 0x78);
    private static readonly Brush RotText = Frost(0xFF, 0xB4, 0xB8);
    private static readonly Brush Dunkel = Frost(0x09, 0x09, 0x0F);
    private static readonly Brush VioletFlaeche = Frost(0x2A, 0x1A, 0x44);

    private SchrittZustand _zustand = SchrittZustand.Offen;

    public SchrittAnzeige(int nummer, string text)
    {
        Nummer = nummer;
        Text = text;
    }

    public int Nummer { get; }
    public string Text { get; }
    public SchrittZustand Zustand
    {
        get => _zustand;
        set
        {
            if (_zustand == value)
                return;
            _zustand = value;
            foreach (var n in new[] { nameof(Marke), nameof(Rand), nameof(Flaeche), nameof(MarkeFarbe), nameof(TextFarbe), nameof(Zustand) })
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
        }
    }

    public string Marke => _zustand switch
    {
        SchrittZustand.Erledigt => "✓",
        SchrittZustand.Fehler => "!",
        _ => Nummer.ToString()
    };

    public Brush Rand => _zustand switch
    {
        SchrittZustand.Aktiv => Violett,
        SchrittZustand.Erledigt => Gruen,
        SchrittZustand.Fehler => Rot,
        _ => Grau
    };

    public Brush Flaeche => _zustand switch
    {
        SchrittZustand.Aktiv => VioletFlaeche,
        SchrittZustand.Erledigt => Gruen,
        SchrittZustand.Fehler => Rot,
        _ => Dunkel
    };

    public Brush MarkeFarbe => _zustand switch
    {
        SchrittZustand.Aktiv => VioletText,
        SchrittZustand.Erledigt or SchrittZustand.Fehler => Dunkel,
        _ => GrauText
    };

    public Brush TextFarbe => _zustand switch
    {
        SchrittZustand.Aktiv => VioletText,
        SchrittZustand.Erledigt => GruenText,
        SchrittZustand.Fehler => RotText,
        _ => GrauText
    };

    public event PropertyChangedEventHandler PropertyChanged;

    private static Brush Frost(byte r, byte g, byte b)
    {
        var pinsel = new SolidColorBrush(Color.FromRgb(r, g, b));
        pinsel.Freeze();
        return pinsel;
    }
}

/// <summary>
/// Eine Zeile auf der Seite „Downloads“. Der Zustand wird nur von den Schritten der Installation gesetzt
/// (Herunterladen, Prüfen, Installieren, Fertig oder Fehler/Abbruch) und nie aus dem Kartenzustand abgeleitet.
/// So kann ein fertiger Eintrag nicht mit altem „Wird installiert“-Text und laufendem Balken stehen bleiben.
/// </summary>
public sealed class DownloadPosten : INotifyPropertyChanged
{
    private static readonly Brush BalkenViolett = Frost(0xC0, 0x84, 0xFC);
    private static readonly Brush BalkenGruen = Frost(0x3F, 0xCB, 0x6E);
    private static readonly Brush BalkenRot = Frost(0xF0, 0x71, 0x78);
    private static readonly Brush BalkenGrau = Frost(0x7D, 0x7D, 0x90);
    private static readonly Brush TextViolett = Frost(0xD8, 0xB4, 0xFE);
    private static readonly Brush TextGruen = Frost(0x91, 0xDB, 0xAA);
    private static readonly Brush TextRot = Frost(0xFF, 0xB4, 0xB8);
    private static readonly Brush TextGrau = Frost(0xB8, 0xB8, 0xC5);

    private PostenPhase _phase = PostenPhase.Herunterladen;
    private string _hinweis = "";
    private string _groesse = "";
    private string _tempo = "";
    private string _prozent = "";
    private string _fehler = "";
    private double _wert;
    private bool _unbestimmt = true;
    private bool _abbrechen;

    public DownloadPosten()
    {
        Schritte = new ObservableCollection<SchrittAnzeige>
        {
            new(1, "Herunterladen"),
            new(2, "Prüfen"),
            new(3, "Installieren"),
            new(4, "Fertig")
        };
        BeginneDownload();
    }

    public string Id { get; init; }
    public string Name { get; init; }
    public Brush Farbe { get; init; }
    public ObservableCollection<SchrittAnzeige> Schritte { get; }

    public PostenPhase Phase => _phase;
    public string Hinweis => _hinweis;
    public string Groesse => _groesse;
    public string Tempo => _tempo;
    public string Prozent => _prozent;
    public string Fehler => _fehler;
    public double Wert => _wert;
    public bool Unbestimmt => _unbestimmt;
    public bool AbbrechenMoeglich => _abbrechen;
    public bool FehlerSichtbar => !string.IsNullOrWhiteSpace(_fehler);
    public bool WiederholenMoeglich => _phase is PostenPhase.Fehler or PostenPhase.Abgebrochen;
    public bool Beendet => _phase is PostenPhase.Fertig or PostenPhase.Fehler or PostenPhase.Abgebrochen;
    public bool Laeuft => !Beendet;

    public string Kennzeichen => _phase switch
    {
        PostenPhase.Herunterladen => _prozent,
        PostenPhase.Pruefen => "Prüfen",
        PostenPhase.Installieren => "Installieren",
        PostenPhase.Fertig => "Fertig",
        PostenPhase.Fehler => "Fehlgeschlagen",
        _ => "Abgebrochen"
    };

    public Brush KennzeichenFarbe => _phase switch
    {
        PostenPhase.Fertig => TextGruen,
        PostenPhase.Fehler => TextRot,
        PostenPhase.Abgebrochen => TextGrau,
        _ => TextViolett
    };

    public Brush BalkenFarbe => _phase switch
    {
        PostenPhase.Fertig => BalkenGruen,
        PostenPhase.Fehler => BalkenRot,
        PostenPhase.Abgebrochen => BalkenGrau,
        _ => BalkenViolett
    };

    /// <summary>Eine Zeile Klartext zum aktuellen Schritt, mit Größe und Tempo beim Herunterladen.</summary>
    public string Zeile
    {
        get
        {
            var teile = new List<string>();
            if (!string.IsNullOrWhiteSpace(_hinweis))
                teile.Add(_hinweis);
            if (_phase == PostenPhase.Herunterladen)
            {
                if (!string.IsNullOrWhiteSpace(_groesse))
                    teile.Add(_groesse);
                if (!string.IsNullOrWhiteSpace(_tempo))
                    teile.Add(_tempo);
            }
            return string.Join("  ·  ", teile);
        }
    }

    public void BeginneDownload()
    {
        _fehler = "";
        _groesse = "";
        _tempo = "";
        _prozent = "";
        _wert = 0;
        _unbestimmt = true;
        _abbrechen = true;
        _hinweis = "Wird heruntergeladen";
        SetzePhase(PostenPhase.Herunterladen, 0);
    }

    /// <summary>Echter Fortschritt aus dem Download. Ist die Größe unbekannt, läuft der Balken ruhig unbestimmt.</summary>
    public void SetzeDownload(string groesse, string tempo, string prozent, double wert, bool unbestimmt)
    {
        if (_phase != PostenPhase.Herunterladen)
            return;
        _groesse = groesse ?? "";
        _tempo = tempo ?? "";
        _prozent = unbestimmt ? "" : prozent ?? "";
        _wert = Math.Clamp(wert, 0, 100);
        _unbestimmt = unbestimmt;
        Alles();
    }

    public void BeginnePruefung()
    {
        _hinweis = "Die Datei wird auf Echtheit geprüft (Prüfsumme). Das dauert nur einen Moment.";
        _unbestimmt = true;
        _abbrechen = false;
        _prozent = "";
        SetzePhase(PostenPhase.Pruefen, 1);
    }

    public void BeginneInstallation()
    {
        _hinweis = "Wird installiert. Das kann bis zu einer Minute dauern. Dein Lernstand bleibt erhalten.";
        _unbestimmt = true;
        _abbrechen = false;
        _prozent = "";
        SetzePhase(PostenPhase.Installieren, 2);
    }

    public void Fertig(string version)
    {
        _hinweis = string.IsNullOrWhiteSpace(version)
            ? "Fertig. Die Installation ist abgeschlossen."
            : "Fertig. Version " + version + " ist installiert.";
        _fehler = "";
        _wert = 100;
        _unbestimmt = false;
        _abbrechen = false;
        _prozent = "";
        SetzePhase(PostenPhase.Fertig, 4);
    }

    public void Scheitern(string text)
    {
        var schritt = AktuellerSchritt();
        _hinweis = "Die Installation wurde nicht abgeschlossen.";
        _fehler = text ?? "";
        _unbestimmt = false;
        _abbrechen = false;
        _prozent = "";
        SetzePhase(PostenPhase.Fehler, schritt);
    }

    public void Abbrechen()
    {
        _hinweis = "Abgebrochen. Es wurde nichts verändert.";
        _fehler = "";
        _unbestimmt = false;
        _abbrechen = false;
        _prozent = "";
        SetzePhase(PostenPhase.Abgebrochen, AktuellerSchritt());
    }

    private int AktuellerSchritt() => _phase switch
    {
        PostenPhase.Pruefen => 1,
        PostenPhase.Installieren => 2,
        PostenPhase.Fertig => 3,
        _ => Math.Max(0, Schritte.ToList().FindIndex(x => x.Zustand is SchrittZustand.Aktiv or SchrittZustand.Fehler))
    };

    private void SetzePhase(PostenPhase phase, int aktiverSchritt)
    {
        _phase = phase;
        for (var i = 0; i < Schritte.Count; i++)
        {
            Schritte[i].Zustand = phase switch
            {
                PostenPhase.Fertig => SchrittZustand.Erledigt,
                PostenPhase.Fehler when i == aktiverSchritt => SchrittZustand.Fehler,
                PostenPhase.Abgebrochen => i < aktiverSchritt ? SchrittZustand.Erledigt : SchrittZustand.Offen,
                _ => i < aktiverSchritt ? SchrittZustand.Erledigt : i == aktiverSchritt ? SchrittZustand.Aktiv : SchrittZustand.Offen
            };
            if (phase == PostenPhase.Fehler && i < aktiverSchritt)
                Schritte[i].Zustand = SchrittZustand.Erledigt;
            if (phase == PostenPhase.Fehler && i > aktiverSchritt)
                Schritte[i].Zustand = SchrittZustand.Offen;
        }
        Alles();
    }

    private void Alles()
    {
        foreach (var n in new[]
        {
            nameof(Phase), nameof(Hinweis), nameof(Groesse), nameof(Tempo), nameof(Prozent), nameof(Fehler), nameof(Wert),
            nameof(Unbestimmt), nameof(AbbrechenMoeglich), nameof(FehlerSichtbar), nameof(WiederholenMoeglich), nameof(Beendet),
            nameof(Laeuft), nameof(Kennzeichen), nameof(KennzeichenFarbe), nameof(BalkenFarbe), nameof(Zeile)
        })
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }

    public event PropertyChangedEventHandler PropertyChanged;

    private static Brush Frost(byte r, byte g, byte b)
    {
        var pinsel = new SolidColorBrush(Color.FromRgb(r, g, b));
        pinsel.Freeze();
        return pinsel;
    }
}
