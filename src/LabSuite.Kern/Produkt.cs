namespace LabSuite;

/// <summary>Feste Angaben zur Suite. Weitere Lern-Labs kommen in <see cref="Katalog"/> dazu.</summary>
public static class Produkt
{
    public const string Name = "DEV Suite";
    public const string Version = "0.3.7";
    public const string Entwickler = "Willi Gering";
    public const string Firma = "Gering Digital";
    public const string UserAgent = "LabSuite/" + Version + " (Gering Digital)";
    public const string Repo = "willigering/LabSuite";
    public const string SetupName = "LabSuite-Setup.exe";
    public const string ExeName = "LabSuite.exe";
    public const string Seite = "https://geringdigital.de/labsuite/";

    public static LabEintrag Suite { get; } = new LabEintrag
    {
        Id = "labsuite",
        Name = Name,
        Kuerzel = "GD",
        Beschreibung = "Installiert, öffnet und aktualisiert die IT-Lernprogramme.",
        Kurz = "JSLab, PythonLab, C#Lab, PowerShellLab, SQLLab, NetLab, LinuxLab und FixLab",
        Farbwort = "",
        Farbe = "#C084FC",
        Repo = Repo,
        SetupName = SetupName,
        ExeName = ExeName,
        UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\LabSuite",
        AppKey = @"Software\Gering Digital\LabSuite",
        StandardOrdner = "LabSuite",
        Seite = Seite,
        IconDatei = "app.ico",
        TitelDatei = "logo.png",
        TitelIstKachel = false
    };
}

