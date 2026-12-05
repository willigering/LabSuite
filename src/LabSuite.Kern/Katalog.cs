namespace LabSuite;

/// <summary>
/// Ein Lernprogramm in der Suite. Ein neuer Eintrag reicht, damit es in der Oberfläche erscheint.
/// C#Lab und SharpLab sind dasselbe Programm und stehen hier nur einmal.
/// </summary>
public sealed class LabEintrag
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Kuerzel { get; init; }
    public string Beschreibung { get; init; }
    public string Kurz { get; init; }
    /// <summary>Wort in der Beschreibung, das die Farbe des Labs trägt.</summary>
    public string Farbwort { get; init; }
    public string Farbe { get; init; }
    public string Repo { get; init; }
    public string SetupName { get; init; }
    public string ExeName { get; init; }
    public string UninstallKey { get; init; }
    public string AppKey { get; init; }
    public string StandardOrdner { get; init; }
    public string Seite { get; init; }
    public string IconDatei { get; init; }
    public string TitelDatei { get; init; }
    /// <summary>Die Website-Kachel enthält Icon und Titel schon. Sonst zeichnet die Karte sie darüber.</summary>
    public bool TitelIstKachel { get; init; }
}

public static class Katalog
{
    /// <summary>Die Lernprogramme. Convy, Desk Control und Spiele gehören nicht hierher.</summary>
    public static IReadOnlyList<LabEintrag> Alle { get; } = new LabEintrag[]
    {
        new LabEintrag
        {
            Id = "jslab",
            Name = "JSLab",
            Kuerzel = "JS",
            Beschreibung = "Der interaktive JavaScript-Trainer",
            Kurz = "JavaScript lernen",
            Farbwort = "JavaScript",
            Farbe = "#F7DF1E",
            Repo = "willigering/JSLab",
            SetupName = "JSLab-Setup.exe",
            ExeName = "JSLab.exe",
            UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\JSLab",
            AppKey = @"Software\Gering Digital\JSLab",
            StandardOrdner = "JSLab",
            Seite = "https://geringdigital.de/jslab/",
            IconDatei = "jslab.ico",
            TitelDatei = "jslab-titel.png",
            TitelIstKachel = true
        },
        new LabEintrag
        {
            Id = "pythonlab",
            Name = "PythonLab",
            Kuerzel = "PY",
            Beschreibung = "Der interaktive Python-Trainer",
            Kurz = "Python Schritt für Schritt",
            Farbwort = "Python",
            Farbe = "#FFD43B",
            Repo = "willigering/PythonLab",
            SetupName = "PythonLab-Setup.exe",
            ExeName = "PythonLab.exe",
            UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\PythonLab",
            AppKey = @"Software\Gering Digital\PythonLab",
            StandardOrdner = "PythonLab",
            Seite = "https://geringdigital.de/pythonlab/",
            IconDatei = "pythonlab.ico",
            TitelDatei = "pythonlab-titel.png",
            TitelIstKachel = true
        },
        new LabEintrag
        {
            Id = "csharplab",
            Name = "C#Lab",
            Kuerzel = "C#",
            Beschreibung = "Der interaktive C#-Trainer",
            Kurz = "C# verstehen und anwenden",
            Farbwort = "C#",
            Farbe = "#3FCB6E",
            // Sichtbarer Name ist C#Lab. Release, Exe und Registry heißen weiterhin SharpLab.
            Repo = "willigering/SharpLab",
            SetupName = "SharpLab-Setup.exe",
            ExeName = "SharpLab.exe",
            UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SharpLab",
            AppKey = @"Software\Gering Digital\SharpLab",
            StandardOrdner = "SharpLab",
            Seite = "https://geringdigital.de/sharplab/",
            IconDatei = "csharplab.ico",
            TitelDatei = "csharplab-titel.png",
            TitelIstKachel = true
        },
        new LabEintrag
        {
            Id = "sqllab",
            Name = "SQLLab",
            Kuerzel = "SQL",
            Beschreibung = "Der interaktive SQL-Trainer",
            Kurz = "SQL und Datenbanken lernen",
            Farbwort = "SQL",
            Farbe = "#3AA0FF",
            Repo = "willigering/SQLLab",
            SetupName = "SQLLab-Setup.exe",
            ExeName = "SQLLab.exe",
            UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SQLLab",
            AppKey = @"Software\Gering Digital\SQLLab",
            StandardOrdner = "SQLLab",
            Seite = "",
            IconDatei = "sqllab.ico",
            TitelDatei = "sqllab-titel.png",
            TitelIstKachel = false
        }
    };
}
