namespace LabSuite;

public static class Versionen
{
    public static string OhneV(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";
        text = text.Trim();
        if (text.Length > 1 && (text[0] == 'v' || text[0] == 'V') && char.IsDigit(text[1]))
            return text.Substring(1);
        return text;
    }

    public static bool TryParse(string text, out Version version)
    {
        version = null;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        text = OhneV(text);
        var plus = text.IndexOf('+');
        if (plus >= 0)
            text = text.Substring(0, plus);
        var leer = text.IndexOf(' ');
        if (leer >= 0)
            text = text.Substring(0, leer);
        if (!Version.TryParse(text, out version))
            return false;
        version = new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
        return true;
    }

    /// <summary>Negativ, wenn a älter als b ist. Gleiche dreistellige Nummern sind gleich, auch mit „v“ oder vierter Stelle.</summary>
    public static int Compare(string a, string b)
    {
        var ha = TryParse(a, out var va);
        var hb = TryParse(b, out var vb);
        if (!ha && !hb)
            return 0;
        if (!ha)
            return -1;
        if (!hb)
            return 1;
        return va.CompareTo(vb);
    }

    public static bool IstNeuer(string verfuegbar, string installiert)
    {
        if (string.IsNullOrWhiteSpace(verfuegbar) || string.IsNullOrWhiteSpace(installiert))
            return false;
        return Compare(verfuegbar, installiert) > 0;
    }
}
