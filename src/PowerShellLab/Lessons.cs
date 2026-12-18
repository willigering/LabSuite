namespace PowerShellLab;

public sealed record Testfall(string Eingabe, string Ausgabe);
public sealed record Aufgabe(string Id, string Titel, string Text, string Start, string Tipp, string Loesung, params Testfall[] Tests);

public static class Lernpfad
{
    private static Testfall T(string input, string output) => new(input, output);
    private static Aufgabe A(string id, string titel, string text, string start, string tipp, string loesung, params Testfall[] tests)
        => new(id, titel, text, start, tipp, loesung, tests);

    public static readonly Aufgabe[] Alle =
    [
        A("echo", "01 · Cmdlets & Ausgabe", "Gib exakt PowerShell bereit aus. Cmdlets folgen oft dem Muster Verb-Substantiv, z. B. Write-Output.",
            "# Schreibe dein erstes Cmdlet.\n", "Write-Output 'Text' gibt einen Wert in die Pipeline.",
            "Write-Output 'PowerShell bereit'", T("", "PowerShell bereit")),
        A("variable", "02 · Variablen", "Lies den Servernamen aus $env:LAB_INPUT, speichere ihn in $server und gib ihn im Format Server: NAME aus.",
            "$server = $env:LAB_INPUT\n", "In doppelten Anführungszeichen wird $server durch seinen Wert ersetzt.",
            "$server = $env:LAB_INPUT\nWrite-Output \"Server: $server\"", T("DC01", "Server: DC01"), T("FILE02", "Server: FILE02")),
        A("types", "03 · Datentypen", "Die Eingabe enthält die Anzahl der Benutzer als Text. Wandle sie in int um und gib die Anzahl plus 5 aus.",
            "$anzahl = $env:LAB_INPUT\n", "[int]$anzahl wandelt die Zeichenfolge in eine Ganzzahl um.",
            "$anzahl = [int]$env:LAB_INPUT\n$anzahl + 5", T("12", "17"), T("0", "5")),
        A("if", "04 · Bedingungen", "Die Zahl in der Eingabe ist der freie Speicher in GB. Gib bei weniger als 10 GB Warnung aus, sonst OK.",
            "$frei = [int]$env:LAB_INPUT\n", "PowerShell verwendet -lt für kleiner als, -gt für größer als und -eq für Gleichheit.",
            "$frei = [int]$env:LAB_INPUT\nif ($frei -lt 10) { 'Warnung' } else { 'OK' }", T("9", "Warnung"), T("10", "OK"), T("42", "OK")),
        A("switch", "05 · switch", "Ordne den eingegebenen Dienststatus zu: Running → Aktiv, Stopped → Gestoppt, alles andere → Unbekannt.",
            "$status = $env:LAB_INPUT\n", "switch ($status) { 'Running' { 'Aktiv' } default { 'Unbekannt' } }",
            "switch ($env:LAB_INPUT) { 'Running' { 'Aktiv' } 'Stopped' { 'Gestoppt' } default { 'Unbekannt' } }", T("Running", "Aktiv"), T("Stopped", "Gestoppt"), T("Paused", "Unbekannt")),
        A("foreach", "06 · foreach", "Lies kommagetrennte Rechnernamen und gib für jeden Rechner eine Zeile im Format PC: NAME aus.",
            "$rechner = $env:LAB_INPUT -split ','\n", "foreach ($pc in $rechner) durchläuft jedes Element.",
            "$rechner = $env:LAB_INPUT -split ','\nforeach ($pc in $rechner) { \"PC: $pc\" }", T("PC01,PC02", "PC: PC01\nPC: PC02"), T("NAS", "PC: NAS")),
        A("for", "07 · for-Schleife", "Die Eingabe enthält die Anzahl neuer Arbeitsplätze. Gib die Namen PC1 bis PCn zeilenweise aus.",
            "$n = [int]$env:LAB_INPUT\n", "for ($i = 1; $i -le $n; $i++) { \"PC$i\" }",
            "$n = [int]$env:LAB_INPUT\nfor ($i = 1; $i -le $n; $i++) { \"PC$i\" }", T("3", "PC1\nPC2\nPC3"), T("1", "PC1"), T("0", "")),
        A("array", "08 · Arrays", "Zerlege die kommagetrennte Eingabe in ein Array von Hostnamen. Gib die Anzahl der Elemente aus.",
            "# Eingabe zerlegen\n", "Nutze -split ',' und anschließend .Count.",
            "$hostsListe = $env:LAB_INPUT -split ','\n$hostsListe.Count", T("dc01,dc02,router", "3"), T("router", "1")),
        A("hashtable", "09 · Hashtables", "In der Hashtable stehen Standardports. Gib den Port des eingegebenen Dienstes aus. Ist er unbekannt, gib unbekannt aus.",
            "$ports = @{ http = 80; https = 443; ssh = 22 }\n$name = $env:LAB_INPUT\n", "$ports.ContainsKey($name) prüft, ob der Schlüssel vorhanden ist.",
            "$ports = @{ http = 80; https = 443; ssh = 22 }\n$name = $env:LAB_INPUT\nif ($ports.ContainsKey($name)) { $ports[$name] } else { 'unbekannt' }", T("https", "443"), T("ssh", "22"), T("dns", "unbekannt")),
        A("object", "10 · Objekte", "Erstelle aus dem eingegebenen Hostnamen ein PSCustomObject mit Name und Status (Online). Gib die Name-Eigenschaft aus.",
            "$name = $env:LAB_INPUT\n", "$obj = [PSCustomObject]@{ Name = $name; Status = 'Online' }; $obj.Name",
            "$obj = [PSCustomObject]@{ Name = $env:LAB_INPUT; Status = 'Online' }\n$obj.Name", T("PC01", "PC01"), T("NAS02", "NAS02")),
        A("pipeline", "11 · Pipeline", "Die Eingabe enthält kommagetrennte Zahlen. Wandle sie in Zahlen um und gib nur Werte größer als 50 aus, jeweils eine Zeile.",
            "$werte = $env:LAB_INPUT -split ',' | ForEach-Object { [int]$_ }\n", "Leite $werte mit | an Where-Object { $_ -gt 50 } weiter.",
            "$werte = $env:LAB_INPUT -split ',' | ForEach-Object { [int]$_ }\n$werte | Where-Object { $_ -gt 50 }", T("20,51,80,40", "51\n80"), T("20,50", ""), T("99", "99")),
        A("sort", "12 · Sortieren", "Gib die Zahlen aus der kommagetrennten Eingabe absteigend aus (numerisch, nicht alphabetisch).",
            "$werte = $env:LAB_INPUT -split ',' | ForEach-Object { [int]$_ }\n", "Sort-Object -Descending",
            "$werte = $env:LAB_INPUT -split ',' | ForEach-Object { [int]$_ }\n$werte | Sort-Object -Descending", T("2,100,10", "100\n10\n2"), T("2,1", "2\n1")),
        A("select", "13 · Select-Object", "Die Eingabe enthält kommagetrennte Rechner. Erstelle Objekte mit den Eigenschaften Name und Status und gib nur die Namen der ersten beiden Objekte aus.",
            "$pcs = $env:LAB_INPUT -split ',' | ForEach-Object { [PSCustomObject]@{ Name = $_; Status = 'Online' } }\n", "Select-Object -First 2 -ExpandProperty Name liefert die Namen als Text.",
            "$pcs = $env:LAB_INPUT -split ',' | ForEach-Object { [PSCustomObject]@{ Name = $_; Status = 'Online' } }\n$pcs | Select-Object -First 2 -ExpandProperty Name", T("A,B,C", "A\nB"), T("NAS", "NAS")),
        A("function", "14 · Funktionen", "Ergänze die Funktion Get-KiB. Sie erhält Bytes und gibt nur die Anzahl ganzer KiB zurück. 1 KiB = 1024 Bytes.",
            "function Get-KiB {\n    param([int]$Bytes)\n    # Deine Lösung\n}\nGet-KiB -Bytes ([int]$env:LAB_INPUT)\n", "Benutze [math]::Floor($Bytes / 1024), um abzurunden.",
            "function Get-KiB { param([int]$Bytes) [math]::Floor($Bytes / 1024) }\nGet-KiB -Bytes ([int]$env:LAB_INPUT)", T("2048", "2"), T("1023", "0"), T("8192", "8")),
        A("files", "15 · Dateien", "Schreibe die Eingabe in eine lokale Datei notiz.txt im temporären Arbeitsordner. Lies sie anschließend wieder aus und gib ihren Inhalt aus.",
            "# Verwende nur die Datei notiz.txt im Arbeitsordner.\n", "Set-Content -LiteralPath 'notiz.txt' -Value $env:LAB_INPUT; Get-Content -LiteralPath 'notiz.txt'",
            "Set-Content -LiteralPath 'notiz.txt' -Value $env:LAB_INPUT\nGet-Content -LiteralPath 'notiz.txt'", T("Ticket offen", "Ticket offen"), T("Backup OK", "Backup OK")),
        A("json", "16 · JSON", "Lies aus der JSON-Eingabe das Feld hostname und gib den Wert aus.",
            "$json = $env:LAB_INPUT\n", "ConvertFrom-Json wandelt JSON in ein PowerShell-Objekt um.",
            "($env:LAB_INPUT | ConvertFrom-Json).hostname", T("{\"hostname\":\"server01\"}", "server01"), T("{\"hostname\":\"router\"}", "router")),
        A("csv", "17 · CSV", "Die Eingabe ist CSV mit den Spalten Name und Abteilung. Gib die Namen aller Mitarbeiter der IT aus, jeweils eine Zeile.",
            "$daten = $env:LAB_INPUT | ConvertFrom-Csv\n", "Where-Object { $_.Abteilung -eq 'IT' } | Select-Object -ExpandProperty Name",
            "$daten = $env:LAB_INPUT | ConvertFrom-Csv\n$daten | Where-Object { $_.Abteilung -eq 'IT' } | Select-Object -ExpandProperty Name", T("Name,Abteilung\nAda,IT\nBen,HR\nCem,IT", "Ada\nCem"), T("Name,Abteilung\nMia,HR", "")),
        A("error", "18 · try / catch", "Versuche, die Eingabe mit [int] umzuwandeln. Gib die Ganzzahl aus; bei ungültiger Eingabe stattdessen Fehler.",
            "try {\n    # Konvertiere hier\n} catch {\n    # Fehler behandeln\n}\n", "Im catch-Block läuft der Code, wenn die Konvertierung fehlschlägt.",
            "try { [int]$env:LAB_INPUT } catch { 'Fehler' }", T("42", "42"), T("abc", "Fehler")),
        A("process", "19 · Prozesse abfragen", "Finde den aktuell ausführenden PowerShell-Prozess mit Get-Process -Id $PID. Prüfe, ob er existiert, und gib dann Gefunden aus. Es werden keine Prozesse beendet.",
            "# $PID ist die ID dieser PowerShell-Sitzung.\n", "if (Get-Process -Id $PID -ErrorAction SilentlyContinue) { 'Gefunden' }",
            "if (Get-Process -Id $PID -ErrorAction SilentlyContinue) { 'Gefunden' }", T("", "Gefunden")),
        A("services", "20 · Dienste abfragen", "Zähle mit Get-Service und Measure-Object die auf diesem Windows-PC vorhandenen Dienste. Gib Dienste vorhanden aus, wenn die Anzahl größer als null ist. Dienste werden nicht verändert.",
            "# Nur lesender Zugriff.\n", "$anzahl = (Get-Service | Measure-Object).Count; if ($anzahl -gt 0) { 'Dienste vorhanden' }",
            "$anzahl = (Get-Service | Measure-Object).Count\nif ($anzahl -gt 0) { 'Dienste vorhanden' }", T("", "Dienste vorhanden")),
        A("ad", "21 · Benutzerverwaltung (Simulation)", "Die JSON-Eingabe simuliert AD-Benutzer mit Name und Enabled. Gib nur die Namen deaktivierter Konten aus. Es wird kein echtes Active Directory verändert.",
            "$benutzer = $env:LAB_INPUT | ConvertFrom-Json\n", "Where-Object { -not $_.Enabled } | Select-Object -ExpandProperty Name",
            "$benutzer = $env:LAB_INPUT | ConvertFrom-Json\n$benutzer | Where-Object { -not $_.Enabled } | Select-Object -ExpandProperty Name", T("[{\"Name\":\"Ada\",\"Enabled\":true},{\"Name\":\"Ben\",\"Enabled\":false}]", "Ben"), T("[{\"Name\":\"Cem\",\"Enabled\":true}]", "")),
        A("project", "22 · Praxis: Log-Auswertung", "Lies eine kommagetrennte Liste von Log-Leveln. Zähle ERROR-Einträge mit Where-Object und Measure-Object. Gib Fehler: X aus.",
            "$level = $env:LAB_INPUT -split ','\n", "$n = ($level | Where-Object { $_ -eq 'ERROR' } | Measure-Object).Count",
            "$level = $env:LAB_INPUT -split ','\n$n = ($level | Where-Object { $_ -eq 'ERROR' } | Measure-Object).Count\n\"Fehler: $n\"", T("INFO,ERROR,WARN,ERROR", "Fehler: 2"), T("INFO,WARN", "Fehler: 0"), T("ERROR", "Fehler: 1"))
    ];
}
