namespace LabSuite;

public sealed class InstallationsBefund
{
    public bool ExeDa { get; init; }
    public bool RegistryDa { get; init; }
    public string Version { get; init; }
    public string Ordner { get; init; }
    public string ExePfad { get; init; }
    public string QuietUninstall { get; init; }
    /// <summary>Wahr, wenn die exe über einen manuell gewählten Ordner erkannt wurde und nicht über die Registry.</summary>
    public bool Portable { get; init; }
}

/// <summary>
/// Liest eine vorhandene Installation nur aus dem Benutzer-Schlüssel (HKCU) und prüft, ob die exe dort liegt.
/// Eine Debug-exe im Quellordner ohne diesen Schlüssel zählt nicht als Installation.
/// </summary>
public static class Installation
{
    public static bool IstErwarteteExe(string exeName, string pfad, Func<string, bool> dateiDa)
    {
        if (string.IsNullOrWhiteSpace(exeName) || string.IsNullOrWhiteSpace(pfad) || dateiDa == null)
            return false;
        string name;
        try
        {
            name = Path.GetFileName(pfad.Trim().Trim('"'));
        }
        catch (ArgumentException)
        {
            return false;
        }
        if (!string.Equals(name, exeName, StringComparison.OrdinalIgnoreCase))
            return false;
        return dateiDa(pfad.Trim().Trim('"'));
    }

    public static InstallationsBefund Lesen(
        LabEintrag lab,
        Func<string, string, string> wert,
        Func<string, bool> dateiDa,
        Func<string, string> dateiVersion,
        string portablePfad = null)
    {
        var version = Leer(wert(lab.UninstallKey, "DisplayVersion"));
        var ort = Leer(wert(lab.UninstallKey, "InstallLocation"));
        if (ort == null)
            ort = Leer(wert(lab.AppKey, "InstallDir"));
        var quiet = Leer(wert(lab.UninstallKey, "QuietUninstallString"));
        var icon = Leer(wert(lab.UninstallKey, "DisplayIcon"));
        var registry = version != null || ort != null || quiet != null || icon != null;

        string exe = null;
        if (ort != null)
            exe = Path.Combine(ort.Trim().Trim('"'), lab.ExeName);

        if ((exe == null || !dateiDa(exe)) && icon != null)
        {
            var pfad = icon.Trim().Trim('"');
            var komma = pfad.IndexOf(',');
            if (komma > 0)
                pfad = pfad.Substring(0, komma).Trim().Trim('"');
            if (pfad.EndsWith(lab.ExeName, StringComparison.OrdinalIgnoreCase) && dateiDa(pfad))
            {
                exe = pfad;
                ort = Path.GetDirectoryName(pfad);
            }
        }

        var da = exe != null && dateiDa(exe);
        if (da && version == null && dateiVersion != null)
            version = Leer(dateiVersion(exe));

        var portable = false;
        if (!da && IstErwarteteExe(lab.ExeName, portablePfad, dateiDa))
        {
            exe = portablePfad.Trim().Trim('"');
            ort = Path.GetDirectoryName(exe);
            da = true;
            portable = true;
            quiet = null;
            if (dateiVersion != null)
                version = Leer(dateiVersion(exe)) ?? version;
        }

        return new InstallationsBefund
        {
            ExeDa = da,
            RegistryDa = registry,
            Version = version,
            Ordner = ort,
            ExePfad = da ? exe : null,
            QuietUninstall = quiet,
            Portable = portable
        };
    }

    public static string Zielordner(string wurzel, string standardOrdner)
    {
        if (string.IsNullOrWhiteSpace(wurzel))
            wurzel = Einstellungen.StandardOrt();
        return Path.Combine(wurzel.Trim().TrimEnd('\\', '/'), standardOrdner);
    }

    private static string Leer(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        return text.Trim();
    }
}

/// <summary>Stille NSIS-Argumente. /D steht ohne Anführungszeichen am Ende und nur bei einer Neuinstallation.</summary>
public static class InstallBefehl
{
    public static string Argumente(bool registryDa, string zielOrdner)
    {
        if (registryDa || string.IsNullOrWhiteSpace(zielOrdner))
            return "/S";
        var ziel = zielOrdner.Trim().TrimEnd('\\', '/');
        return "/S /D=" + ziel;
    }
}

public static class BefehlTeilen
{
    public static (string Datei, string Argumente) Teilen(string befehl)
    {
        if (string.IsNullOrWhiteSpace(befehl))
            return (null, null);
        befehl = befehl.Trim();
        if (befehl.StartsWith("\"", StringComparison.Ordinal))
        {
            var ende = befehl.IndexOf('"', 1);
            if (ende < 0)
                return (befehl.Trim('"'), "");
            var datei = befehl.Substring(1, ende - 1);
            var rest = befehl.Substring(ende + 1).Trim();
            return (datei, rest);
        }
        var leer = befehl.IndexOf(' ');
        if (leer < 0)
            return (befehl, "");
        return (befehl.Substring(0, leer), befehl.Substring(leer + 1).Trim());
    }
}
