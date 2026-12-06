using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace LabSuite;

public sealed class DownloadPosten : INotifyPropertyChanged
{
    private string _status = "";
    private string _groesse = "";
    private string _tempo = "";
    private string _prozent = "";
    private string _fehler = "";
    private double _wert;
    private bool _unbestimmt = true;
    private bool _abbrechen;
    private bool _wiederholen;

    public string Id { get; init; }
    public string Name { get; init; }
    public Brush Farbe { get; init; }
    public string Status { get => _status; set => Setze(ref _status, value); }
    public string Groesse { get => _groesse; set => Setze(ref _groesse, value); }
    public string Tempo { get => _tempo; set => Setze(ref _tempo, value); }
    public string Prozent { get => _prozent; set => Setze(ref _prozent, value); }
    public string Fehler { get => _fehler; set => Setze(ref _fehler, value); }
    public double Wert { get => _wert; set => Setze(ref _wert, value); }
    public bool Unbestimmt { get => _unbestimmt; set => Setze(ref _unbestimmt, value); }
    public bool AbbrechenMoeglich { get => _abbrechen; set => Setze(ref _abbrechen, value); }
    public bool WiederholenMoeglich { get => _wiederholen; set => Setze(ref _wiederholen, value); }
    public bool FehlerSichtbar => !string.IsNullOrWhiteSpace(_fehler);
    public string Zeile
    {
        get
        {
            var teile = new List<string>();
            if (!string.IsNullOrWhiteSpace(_status))
                teile.Add(_status);
            if (!string.IsNullOrWhiteSpace(_groesse))
                teile.Add(_groesse);
            if (!string.IsNullOrWhiteSpace(_tempo))
                teile.Add(_tempo);
            return string.Join("  ·  ", teile);
        }
    }

    public void Uebernehmen(LabKarte karte)
    {
        Status = karte.StatusText;
        Groesse = karte.FortschrittText;
        Tempo = karte.GeschwindigkeitText;
        Prozent = karte.ProzentText;
        Wert = karte.FortschrittWert;
        Unbestimmt = karte.FortschrittUnbestimmt || karte.Zustand != LabZustand.DownloadLaeuft;
        AbbrechenMoeglich = karte.AbbrechenSichtbar;
        WiederholenMoeglich = karte.Zustand == LabZustand.Fehler;
        Fehler = karte.Zustand == LabZustand.DownloadLaeuft ? "" : karte.FehlerText;
    }

    public event PropertyChangedEventHandler PropertyChanged;

    private void Setze<T>(ref T feld, T wert, [CallerMemberName] string name = null)
    {
        if (EqualityComparer<T>.Default.Equals(feld, wert))
            return;
        feld = wert;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        if (name == nameof(Fehler))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FehlerSichtbar)));
        if (name is nameof(Status) or nameof(Groesse) or nameof(Tempo))
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Zeile)));
    }
}
