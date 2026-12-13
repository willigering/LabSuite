using System.Text.Json;

namespace LabSuite;

/// <summary>Ergebnis einer Installation oder eines Updates: Erfolg nur, wenn der Installer sauber endete UND die erwartete Version installiert ist.</summary>
public sealed class InstallBewertung
{
    public bool Erfolg { get; init; }
    public string Meldung { get; init; } = "";
}

public static class InstallErgebnis
{
    public static InstallBewertung Bewerten(int? exitCode, bool exeDa, string installierteVersion, string erwarteteVersion)
    {
        if (exitCode == null)
            return Fehler("Das Setup konnte nicht gestartet werden.");
        if (exitCode.Value != 0)
            return Fehler(exitCode.Value == 1
                ? "Die Installation wurde abgebrochen."
                : $"Die Installation ist fehlgeschlagen (Code {exitCode.Value}). Wenn die Anwendung noch läuft, schließe sie und versuche es erneut.");
        if (!exeDa)
            return Fehler("Das Setup meldet Erfolg, die Anwendung wurde aber nicht gefunden.");
        if (!string.IsNullOrWhiteSpace(erwarteteVersion))
        {
            if (string.IsNullOrWhiteSpace(installierteVersion))
                return Fehler("Die installierte Version konnte nicht gelesen werden. Erwartet wurde " + Versionen.OhneV(erwarteteVersion) + ".");
            if (Versionen.Compare(installierteVersion, erwarteteVersion) != 0)
                return Fehler($"Installiert ist Version {Versionen.OhneV(installierteVersion)}, erwartet wurde {Versionen.OhneV(erwarteteVersion)}. Das Update wurde nicht übernommen.");
        }
        return new InstallBewertung { Erfolg = true, Meldung = "Version " + Versionen.OhneV(installierteVersion ?? erwarteteVersion ?? "") + " ist installiert." };
    }

    private static InstallBewertung Fehler(string text) => new() { Erfolg = false, Meldung = text };
}

/// <summary>Das Update-Skript der Suite schreibt sein Ergebnis in eine Datei; die neue oder alte Suite zeigt es beim nächsten Start.</summary>
public sealed class SuiteUpdateStatus
{
    public bool Erfolg { get; set; }
    public int ExitCode { get; set; }
    public string Erwartet { get; set; } = "";
    public string Installiert { get; set; } = "";
    public string Zeit { get; set; } = "";

    public const string DateiName = "update-status.json";

    public static SuiteUpdateStatus Lesen(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;
        try
        {
            return JsonSerializer.Deserialize<SuiteUpdateStatus>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Null bei Erfolg: dann gibt es nichts zu melden.</summary>
    public string FehlerText()
    {
        if (Erfolg)
            return null;
        var b = InstallErgebnis.Bewerten(ExitCode, !string.IsNullOrWhiteSpace(Installiert), Installiert, Erwartet);
        var text = b.Erfolg ? "Das Update der DEV Suite wurde nicht übernommen." : b.Meldung;
        return "Das letzte Update der DEV Suite hat nicht geklappt. " + text + " Die bisherige Version läuft weiter.";
    }
}
