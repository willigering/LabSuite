using System.Globalization;

namespace LabSuite;

public static class GroessenText
{
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public static string Kurz(long bytes)
    {
        if (bytes < 0)
            return "";
        var mb = bytes / 1048576d;
        if (mb >= 10)
            return Math.Round(mb, MidpointRounding.AwayFromZero).ToString("0", De) + " MB";
        if (mb >= 0.1)
            return mb.ToString("0.0", De) + " MB";
        var kb = Math.Max(1, (bytes + 1023) / 1024);
        return kb.ToString("0", De) + " KB";
    }

    public static string Fortschritt(long bisher, long gesamt)
    {
        if (gesamt > 0)
            return Kurz(bisher) + " von " + Kurz(gesamt);
        if (bisher > 0)
            return Kurz(bisher);
        return "Wird heruntergeladen";
    }
}

public static class TextTeilen
{
    public static (string Davor, string Wort, string Danach) Farbwort(string text, string wort)
    {
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(wort))
            return (text ?? "", "", "");
        var stelle = text.IndexOf(wort, StringComparison.Ordinal);
        if (stelle < 0)
            return (text, "", "");
        return (text.Substring(0, stelle), wort, text.Substring(stelle + wort.Length));
    }
}

public enum AppAnsicht
{
    Alle,
    Installiert,
    Updates
}

public static class Filter
{
    public static bool Passt(string name, string beschreibung, string kurz, string kuerzel, bool installiert, bool nurMeine, string suche)
    {
        return Passt(name, beschreibung, kurz, kuerzel, installiert, false, nurMeine ? AppAnsicht.Installiert : AppAnsicht.Alle, suche);
    }

    public static bool Passt(string name, string beschreibung, string kurz, string kuerzel, bool installiert, bool update, AppAnsicht ansicht, string suche)
    {
        if (ansicht == AppAnsicht.Installiert && !installiert)
            return false;
        if (ansicht == AppAnsicht.Updates && !update)
            return false;
        if (string.IsNullOrWhiteSpace(suche))
            return true;
        suche = suche.Trim();
        return Enthaelt(name, suche) || Enthaelt(beschreibung, suche) || Enthaelt(kurz, suche) || Enthaelt(kuerzel, suche);
    }

    private static bool Enthaelt(string text, string suche)
    {
        return !string.IsNullOrEmpty(text) && text.Contains(suche, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Lernstände liegen außerhalb des Installationsordners. Updates und die Deinstallation der Suite löschen sie nicht.
/// </summary>
public static class DatenSchutz
{
    public static readonly string[] Lernordner = { "JSLab", "PythonLab", "CSharpLernen", "SQLLab", "NetLab", "LinuxLab", "FixLab", "PowerShellLab", "LabSuite" };

    public static bool IstGeschuetzt(string ordnerName)
    {
        if (string.IsNullOrWhiteSpace(ordnerName))
            return false;
        return Lernordner.Any(n => string.Equals(n, ordnerName.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
