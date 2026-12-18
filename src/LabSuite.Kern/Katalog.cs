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
    /// <summary>Das Titelbild füllt den oberen Bereich der Karte. Name, Status und Aktionen stehen darunter.</summary>
    public bool TitelIstKachel { get; init; }
    public string CodeDatei { get; init; }
    public IReadOnlyList<CodeZeile> Code { get; init; } = Array.Empty<CodeZeile>();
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
            TitelIstKachel = false,
            CodeDatei = "start.js",
            Code = new[]
            {
                CodeBau.Zeile(CodeBau.Schlussel("const"), CodeBau.Text(" name = "), CodeBau.Zeichen("\"Lab\""), CodeBau.Text(";")),
                CodeBau.Zeile(CodeBau.Text("console.log(name);"))
            }
        },
        new LabEintrag
        {
            Id = "pythonlab",
            Name = "PythonLab",
            Kuerzel = "PY",
            Beschreibung = "Der interaktive Python-Trainer",
            Kurz = "Python Schritt für Schritt",
            Farbwort = "Python",
            Farbe = "#79B5E5",
            Repo = "willigering/PythonLab",
            SetupName = "PythonLab-Setup.exe",
            ExeName = "PythonLab.exe",
            UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\PythonLab",
            AppKey = @"Software\Gering Digital\PythonLab",
            StandardOrdner = "PythonLab",
            Seite = "https://geringdigital.de/pythonlab/",
            IconDatei = "pythonlab.ico",
            TitelDatei = "pythonlab-titel.png",
            TitelIstKachel = false,
            CodeDatei = "start.py",
            Code = new[]
            {
                CodeBau.Zeile(CodeBau.Schlussel("for"), CodeBau.Text(" i "), CodeBau.Schlussel("in"), CodeBau.Text(" range(5):")),
                CodeBau.Zeile(CodeBau.Text("    print(i)"))
            }
        },
        new LabEintrag
        {
            Id = "csharplab",
            Name = "C#Lab",
            Kuerzel = "C#",
            Beschreibung = "Der interaktive C#-Trainer",
            Kurz = "C# und .NET",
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
            TitelIstKachel = false,
            CodeDatei = "Program.cs",
            Code = new[]
            {
                CodeBau.Zeile(CodeBau.Schlussel("string"), CodeBau.Text(" name = "), CodeBau.Zeichen("\"Lab\""), CodeBau.Text(";")),
                CodeBau.Zeile(CodeBau.Text("Console.WriteLine(name);"))
            }
        },
        new LabEintrag
        {
            Id = "powershelllab",
            Name = "PowerShellLab",
            Kuerzel = "PS",
            Beschreibung = "Der interaktive PowerShell-Trainer",
            Kurz = "Windows-Administration und Skripte",
            Farbwort = "PowerShell",
            Farbe = "#4F7EFF",
            // Das eigenständige Modul wird gemeinsam mit der Suite veröffentlicht.
            Repo = "willigering/LabSuite",
            SetupName = "PowerShellLab-Setup.exe",
            ExeName = "PowerShellLab.exe",
            UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\PowerShellLab",
            AppKey = @"Software\Gering Digital\PowerShellLab",
            StandardOrdner = "PowerShellLab",
            Seite = "",
            IconDatei = "powershelllab.ico",
            TitelDatei = "powershelllab-titel.png",
            TitelIstKachel = false,
            CodeDatei = "start.ps1",
            Code = new[]
            {
                CodeBau.Zeile(CodeBau.Schlussel("Get-Process")),
                CodeBau.Zeile(CodeBau.Text("  | "), CodeBau.Schlussel("Select-Object"), CodeBau.Text(" -First 5"))
            }
        },
        new LabEintrag
        {
            Id = "sqllab",
            Name = "SQLLab",
            Kuerzel = "SQL",
            Beschreibung = "Der interaktive SQL-Trainer",
            Kurz = "SQL und Datenbanken",
            Farbwort = "SQL",
            Farbe = "#3AA0FF",
            Repo = "willigering/SQLLab",
            SetupName = "SQLLab-Setup.exe",
            ExeName = "SQLLab.exe",
            UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\SQLLab",
            AppKey = @"Software\Gering Digital\SQLLab",
            StandardOrdner = "SQLLab",
            Seite = "https://geringdigital.de/sqllab/",
            IconDatei = "sqllab.ico",
            TitelDatei = "sqllab-titel.png",
            TitelIstKachel = false,
            CodeDatei = "abfrage.sql",
            Code = new[]
            {
                CodeBau.Zeile(CodeBau.Schlussel("SELECT"), CodeBau.Text(" name")),
                CodeBau.Zeile(CodeBau.Schlussel("FROM"), CodeBau.Text(" students")),
                CodeBau.Zeile(CodeBau.Schlussel("WHERE"), CodeBau.Text(" active = 1;"))
            }
        },
        new LabEintrag
        {
            Id = "netlab",
            Name = "NetLab",
            Kuerzel = "NL",
            Beschreibung = "Die interaktive Netzwerkwerkstatt",
            Kurz = "Netze verstehen und prüfen",
            Farbwort = "Netzwerk",
            Farbe = "#00D9DF",
            Repo = "willigering/NetLab",
            SetupName = "NetLab-Setup.exe",
            ExeName = "NetLab.exe",
            UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\NetLab",
            AppKey = @"Software\Gering Digital\NetLab",
            StandardOrdner = "NetLab",
            Seite = "https://geringdigital.de/netlab/",
            IconDatei = "netlab.ico",
            TitelDatei = "netlab-titel.png",
            TitelIstKachel = false,
            CodeDatei = "ping",
            Code = new[]
            {
                CodeBau.Zeile(CodeBau.Text("ping 192.168.20.10"))
            }
        },
        new LabEintrag
        {
            Id = "linuxlab",
            Name = "LinuxLab",
            Kuerzel = "LX",
            Beschreibung = "Der interaktive Linux-Trainer",
            Kurz = "Linux im Terminal",
            Farbwort = "Linux",
            Farbe = "#F28C28",
            Repo = "willigering/LinuxLab",
            SetupName = "LinuxLab-Setup.exe",
            ExeName = "LinuxLab.exe",
            UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\LinuxLab",
            AppKey = @"Software\Gering Digital\LinuxLab",
            StandardOrdner = "LinuxLab",
            Seite = "https://geringdigital.de/linuxlab/",
            IconDatei = "linuxlab.ico",
            TitelDatei = "linuxlab-titel.png",
            TitelIstKachel = false,
            CodeDatei = "terminal",
            Code = new[]
            {
                CodeBau.Zeile(CodeBau.Schlussel("ls"), CodeBau.Text(" -l ~")),
                CodeBau.Zeile(CodeBau.Schlussel("grep"), CodeBau.Text(" -c "), CodeBau.Zeichen("\"Linux\""), CodeBau.Text(" notizen.txt"))
            }
        },
        new LabEintrag
        {
            Id = "fixlab",
            Name = "FixLab",
            Kuerzel = "FX",
            Beschreibung = "Die interaktive Fehlerwerkstatt",
            Kurz = "Störungen finden und beheben",
            Farbwort = "Fehler",
            Farbe = "#A78BFA",
            Repo = "willigering/FixLab",
            SetupName = "FixLab-Setup.exe",
            ExeName = "FixLab.exe",
            UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\FixLab",
            AppKey = @"Software\Gering Digital\FixLab",
            StandardOrdner = "FixLab",
            // Noch keine Produktseite auf geringdigital.de; leer blendet den Menüpunkt aus.
            Seite = "",
            IconDatei = "fixlab.ico",
            TitelDatei = "fixlab-titel.png",
            TitelIstKachel = false,
            CodeDatei = "diagnose",
            Code = new[]
            {
                CodeBau.Zeile(CodeBau.Schlussel("ipconfig"), CodeBau.Text(" /all")),
                CodeBau.Zeile(CodeBau.Schlussel("ping"), CodeBau.Text(" 192.168.178.1"))
            }
        }
    };
}
