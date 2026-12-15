namespace LabSuite;

/// <summary>
/// Downloads liegen nur unter %TEMP%\LabSuite\downloads. Abbruch löscht ausschließlich Dateien in diesem Ordner.
/// </summary>
public static class DownloadPfade
{
    public static string Basis(string temp)
    {
        if (string.IsNullOrWhiteSpace(temp))
            temp = Path.GetTempPath();
        return Path.Combine(temp, "LabSuite", "downloads");
    }

    public static string Datei(string temp, string id, string setupName)
    {
        if (!SichererName(id) || !SichererName(setupName))
            throw new ArgumentException("Unsicherer Downloadname.");
        return Path.Combine(Basis(temp), id, setupName);
    }

    /// <summary>Eindeutiger Pfad je Lauf: zwei Downloads derselben Datei überschreiben sich nie.</summary>
    public static string NeuerLauf() => Guid.NewGuid().ToString("N").Substring(0, 12);

    public static string DateiEindeutig(string temp, string id, string setupName, string lauf)
    {
        if (!SichererName(lauf))
            throw new ArgumentException("Unsicherer Laufname.");
        if (!SichererName(id) || !SichererName(setupName))
            throw new ArgumentException("Unsicherer Downloadname.");
        return Path.Combine(Basis(temp), id, lauf, setupName);
    }

    public static bool DarfEntfernen(string temp, string datei)
    {
        if (string.IsNullOrWhiteSpace(datei))
            return false;
        string voll;
        string basis;
        try
        {
            voll = Path.GetFullPath(datei);
            basis = Path.GetFullPath(Basis(temp));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
        var prefix = basis.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return voll.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    public static bool Entfernen(string temp, string datei)
    {
        if (!DarfEntfernen(temp, datei))
            return false;
        var voll = Path.GetFullPath(datei);
        if (!File.Exists(voll))
            return false;
        try
        {
            File.Delete(voll);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static bool SichererName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;
        if (name != name.Trim())
            return false;
        if (name.Contains("..", StringComparison.Ordinal))
            return false;
        return name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
    }
}

public static class DownloadRegeln
{
    public const string PhaseDownload = "download";
    public const string PhasePruefung = "pruefen";
    public const string PhaseInstallation = "install";

    public static bool DarfAbbrechen(string phase) => phase == PhaseDownload;
}

public static class DownloadTempo
{
    public static string Text(long vorherBytes, long jetztBytes, double sekunden)
    {
        if (sekunden < 0.25 || jetztBytes < vorherBytes)
            return null;
        var rate = (jetztBytes - vorherBytes) / sekunden;
        if (rate < 1)
            return "0 KB/s";
        return GroessenText.Kurz((long)rate) + "/s";
    }
}
