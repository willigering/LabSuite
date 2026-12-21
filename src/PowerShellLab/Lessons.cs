namespace PowerShellLab;

public sealed record Testfall(string Eingabe, string Ausgabe);
public sealed record Aufgabe(string Id, string Titel, string Text, string Start, string Tipp, string Loesung, params Testfall[] Tests)
{
    public Lernhinweis Anleitung => Lernhinweise.Fuer(Id);
    public bool HatEingabe => Tests.Any(t => t.Eingabe.Length > 0);
    public string NeuerKopf => "# " + Titel + "\n# Auftrag: " + Anleitung.Auftrag.Replace("\n", "\n# ") + "\n\n";
    // Previous generated header from 0.3.6. Match exactly before replacing it;
    // never remove or reset the learner's own code or edited comments.
    public string AlterKopf => "# " + Titel + "\n# " + Text.Replace("\n", "\n# ") +
        "\n# Erwartete Ausgabe (Beispiel):\n# " + Tests[0].Ausgabe.Replace("\n", "\n# ") + "\n\n";
    public string KommentierterStart => NeuerKopf + Start;
    public string AktualisiereKopf(string gespeichert)
    {
        var normalized = gespeichert.Replace("\r\n", "\n");
        if (!normalized.StartsWith(AlterKopf, StringComparison.Ordinal)) return gespeichert;
        // Preserve the original code (including its line endings).
        var legacy = gespeichert.StartsWith(AlterKopf, StringComparison.Ordinal)
            ? AlterKopf : AlterKopf.Replace("\n", "\r\n");
        return gespeichert.StartsWith(legacy, StringComparison.Ordinal)
            ? NeuerKopf + gespeichert[legacy.Length..] : gespeichert;
    }
    public Testfall? BeispielFuer(string eingabe) => Tests.FirstOrDefault(t =>
        t.Eingabe.Replace("\r\n", "\n") == eingabe.Replace("\r\n", "\n"));
}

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
        A("help", "02 · Cmdlets entdecken", "Suche mit Get-Command nach dem eingegebenen Cmdlet. Gib nur die Eigenschaft Name aus, wenn es gefunden wird; sonst Unbekannt. Get-Help erklärt anschließend die Syntax.", "$name = $env:LAB_INPUT\n", "Get-Command -Name $name -ErrorAction SilentlyContinue liefert ggf. kein Objekt.", "$name = $env:LAB_INPUT\n$cmd = Get-Command -Name $name -ErrorAction SilentlyContinue\nif ($cmd) { $cmd.Name } else { \"Unbekannt\" }", T("Get-Process", "Get-Process"), T("Get-ChildItem", "Get-ChildItem"), T("Get-LabSuiteNichtVorhanden", "Unbekannt")),
        A("variable", "03 · Variablen", "Lies den Servernamen aus $env:LAB_INPUT, speichere ihn in $server und gib ihn im Format Server: NAME aus.",
            "$server = $env:LAB_INPUT\n", "In doppelten Anführungszeichen wird $server durch seinen Wert ersetzt.",
            "$server = $env:LAB_INPUT\nWrite-Output \"Server: $server\"", T("DC01", "Server: DC01"), T("FILE02", "Server: FILE02")),
        A("types", "04 · Datentypen", "Die Eingabe enthält die Anzahl der Benutzer als Text. Wandle sie in int um und gib die Anzahl plus 5 aus.",
            "$anzahl = $env:LAB_INPUT\n", "[int]$anzahl wandelt die Zeichenfolge in eine Ganzzahl um.",
            "$anzahl = [int]$env:LAB_INPUT\n$anzahl + 5", T("12", "17"), T("0", "5")),
        A("validate", "05 · Eingabe validieren", "Eine Ticketpriorität muss eine ganze Zahl zwischen 1 und 3 sein. Gib Gültig oder Ungültig aus. Auch leere und nichtnumerische Eingaben abfangen.", "$prioritaet = 0\n", "[int]::TryParse nimmt eine Referenz auf eine Variable: [ref]$prioritaet.", "$prioritaet = 0\nif ([int]::TryParse($env:LAB_INPUT,[ref]$prioritaet) -and $prioritaet -ge 1 -and $prioritaet -le 3) { \"Gültig\" } else { \"Ungültig\" }", T("2", "Gültig"), T("4", "Ungültig"), T("abc", "Ungültig"), T("", "Ungültig")),
        A("if", "06 · Bedingungen", "Die Zahl in der Eingabe ist der freie Speicher in GB. Gib bei weniger als 10 GB Warnung aus, sonst OK.",
            "$frei = [int]$env:LAB_INPUT\n", "PowerShell verwendet -lt für kleiner als, -gt für größer als und -eq für Gleichheit.",
            "$frei = [int]$env:LAB_INPUT\nif ($frei -lt 10) { 'Warnung' } else { 'OK' }", T("9", "Warnung"), T("10", "OK"), T("42", "OK")),
        A("switch", "07 · switch", "Ordne den eingegebenen Dienststatus zu: Running → Aktiv, Stopped → Gestoppt, alles andere → Unbekannt.",
            "$status = $env:LAB_INPUT\n", "switch ($status) { 'Running' { 'Aktiv' } default { 'Unbekannt' } }",
            "switch ($env:LAB_INPUT) { 'Running' { 'Aktiv' } 'Stopped' { 'Gestoppt' } default { 'Unbekannt' } }", T("Running", "Aktiv"), T("Stopped", "Gestoppt"), T("Paused", "Unbekannt")),
        A("foreach", "08 · foreach", "Lies kommagetrennte Rechnernamen und gib für jeden Rechner eine Zeile im Format PC: NAME aus.",
            "$rechner = $env:LAB_INPUT -split ','\n", "foreach ($pc in $rechner) durchläuft jedes Element.",
            "$rechner = $env:LAB_INPUT -split ','\nforeach ($pc in $rechner) { \"PC: $pc\" }", T("PC01,PC02", "PC: PC01\nPC: PC02"), T("NAS", "PC: NAS")),
        A("for", "09 · for-Schleife", "Die Eingabe enthält die Anzahl neuer Arbeitsplätze. Gib die Namen PC1 bis PCn zeilenweise aus.",
            "$n = [int]$env:LAB_INPUT\n", "for ($i = 1; $i -le $n; $i++) { \"PC$i\" }",
            "$n = [int]$env:LAB_INPUT\nfor ($i = 1; $i -le $n; $i++) { \"PC$i\" }", T("3", "PC1\nPC2\nPC3"), T("1", "PC1"), T("0", "")),
        A("while", "10 · Warteschleife", "Simuliere einen Support-Retry: Eingabe ist die Anzahl der Versuche. Gib Versuch 1 bis Versuch n aus. Bei 0 keine Ausgabe. Kein echter Netzwerkzugriff.", "$n = [int]$env:LAB_INPUT\n$i = 1\n", "while ($i -le $n) prüft vor jedem Durchlauf. Erhöhe $i.", "$n = [int]$env:LAB_INPUT\n$i = 1\nwhile ($i -le $n) { \"Versuch $i\"; $i++ }", T("3", "Versuch 1\nVersuch 2\nVersuch 3"), T("0", ""), T("1", "Versuch 1")),
        A("array", "11 · Arrays", "Zerlege die kommagetrennte Eingabe in ein Array von Hostnamen. Gib die Anzahl der Elemente aus.",
            "# Eingabe zerlegen\n", "Nutze -split ',' und anschließend .Count.",
            "$hostsListe = $env:LAB_INPUT -split ','\n$hostsListe.Count", T("dc01,dc02,router", "3"), T("router", "1")),
        A("hashtable", "12 · Hashtables", "In der Hashtable stehen Standardports. Gib den Port des eingegebenen Dienstes aus. Ist er unbekannt, gib unbekannt aus.",
            "$ports = @{ http = 80; https = 443; ssh = 22 }\n$name = $env:LAB_INPUT\n", "$ports.ContainsKey($name) prüft, ob der Schlüssel vorhanden ist.",
            "$ports = @{ http = 80; https = 443; ssh = 22 }\n$name = $env:LAB_INPUT\nif ($ports.ContainsKey($name)) { $ports[$name] } else { 'unbekannt' }", T("https", "443"), T("ssh", "22"), T("dns", "unbekannt")),
        A("object", "13 · Objekte", "Erstelle aus dem eingegebenen Hostnamen ein PSCustomObject mit Name und Status (Online). Gib die Name-Eigenschaft aus.",
            "$name = $env:LAB_INPUT\n", "$obj = [PSCustomObject]@{ Name = $name; Status = 'Online' }; $obj.Name",
            "$obj = [PSCustomObject]@{ Name = $env:LAB_INPUT; Status = 'Online' }\n$obj.Name", T("PC01", "PC01"), T("NAS02", "NAS02")),
        A("pipeline", "14 · Pipeline", "Die Eingabe enthält kommagetrennte Zahlen. Wandle sie in Zahlen um und gib nur Werte größer als 50 aus, jeweils eine Zeile.",
            "$werte = $env:LAB_INPUT -split ',' | ForEach-Object { [int]$_ }\n", "Leite $werte mit | an Where-Object { $_ -gt 50 } weiter.",
            "$werte = $env:LAB_INPUT -split ',' | ForEach-Object { [int]$_ }\n$werte | Where-Object { $_ -gt 50 }", T("20,51,80,40", "51\n80"), T("20,50", ""), T("99", "99")),
        A("sort", "15 · Sortieren", "Gib die Zahlen aus der kommagetrennten Eingabe absteigend aus (numerisch, nicht alphabetisch).",
            "$werte = $env:LAB_INPUT -split ',' | ForEach-Object { [int]$_ }\n", "Sort-Object -Descending",
            "$werte = $env:LAB_INPUT -split ',' | ForEach-Object { [int]$_ }\n$werte | Sort-Object -Descending", T("2,100,10", "100\n10\n2"), T("2,1", "2\n1")),
        A("select", "16 · Select-Object", "Die Eingabe enthält kommagetrennte Rechner. Erstelle Objekte mit den Eigenschaften Name und Status und gib nur die Namen der ersten beiden Objekte aus.",
            "$pcs = $env:LAB_INPUT -split ',' | ForEach-Object { [PSCustomObject]@{ Name = $_; Status = 'Online' } }\n", "Select-Object -First 2 -ExpandProperty Name liefert die Namen als Text.",
            "$pcs = $env:LAB_INPUT -split ',' | ForEach-Object { [PSCustomObject]@{ Name = $_; Status = 'Online' } }\n$pcs | Select-Object -First 2 -ExpandProperty Name", T("A,B,C", "A\nB"), T("NAS", "NAS")),
        A("measure", "17 · Speicher summieren", "Addiere kommagetrennte Speichergrößen in GB. Gib nur die Summe aus.", "$zahlen = $env:LAB_INPUT -split \",\" | ForEach-Object { [int]$_ }\n", "Measure-Object -Sum liefert ein Objekt mit Sum.", "$zahlen = $env:LAB_INPUT -split \",\" | ForEach-Object { [int]$_ }\n($zahlen | Measure-Object -Sum).Sum", T("10,20,5", "35"), T("0,0", "0"), T("128", "128")),
        A("group", "18 · Tickets gruppieren", "CSV mit Kategorie. Gib pro Kategorie Anzahl aus, z. B. Netzwerk: 2. Alphabetisch nach Kategorie sortieren.", "$tickets = $env:LAB_INPUT | ConvertFrom-Csv\n", "Group-Object Kategorie erzeugt Name und Count.", "$tickets = $env:LAB_INPUT | ConvertFrom-Csv\n$tickets | Group-Object Kategorie | Sort-Object Name | ForEach-Object { \"$($_.Name): $($_.Count)\" }", T("Kategorie\nNetzwerk\nDrucker\nNetzwerk", "Drucker: 1\nNetzwerk: 2"), T("Kategorie\nBackup", "Backup: 1")),
        A("function", "19 · Funktionen", "Ergänze die Funktion Get-KiB. Sie erhält Bytes und gibt nur die Anzahl ganzer KiB zurück. 1 KiB = 1024 Bytes.",
            "function Get-KiB {\n    param([int]$Bytes)\n    # Deine Lösung\n}\nGet-KiB -Bytes ([int]$env:LAB_INPUT)\n", "Benutze [math]::Floor($Bytes / 1024), um abzurunden.",
            "function Get-KiB { param([int]$Bytes) [math]::Floor($Bytes / 1024) }\nGet-KiB -Bytes ([int]$env:LAB_INPUT)", T("2048", "2"), T("1023", "0"), T("8192", "8")),
        A("error", "20 · try / catch", "Versuche, die Eingabe mit [int] umzuwandeln. Gib die Ganzzahl aus; bei ungültiger Eingabe stattdessen Fehler.",
            "try {\n    # Konvertiere hier\n} catch {\n    # Fehler behandeln\n}\n", "Im catch-Block läuft der Code, wenn die Konvertierung fehlschlägt.",
            "try { [int]$env:LAB_INPUT } catch { 'Fehler' }", T("42", "42"), T("abc", "Fehler")),
        A("paths", "21 · Dateipfade", "Ermittle die Dateiendung eines eingegebenen Windows-Pfads, ohne die Datei zu öffnen. Gib sie klein geschrieben aus; ohne Endung: keine.", "$pfad = $env:LAB_INPUT\n", "[IO.Path]::GetExtension($pfad) liefert die Endung.", "$ext = [IO.Path]::GetExtension($env:LAB_INPUT)\nif ($ext) { $ext.ToLowerInvariant() } else { \"keine\" }", T("C:\\Logs\\System.LOG", ".log"), T("C:\\Temp\\README", "keine")),
        A("files", "22 · Dateien", "Schreibe die Eingabe in eine lokale Datei notiz.txt im temporären Arbeitsordner. Lies sie anschließend wieder aus und gib ihren Inhalt aus.",
            "# Verwende nur die Datei notiz.txt im Arbeitsordner.\n", "Set-Content -LiteralPath 'notiz.txt' -Value $env:LAB_INPUT; Get-Content -LiteralPath 'notiz.txt'",
            "Set-Content -LiteralPath 'notiz.txt' -Value $env:LAB_INPUT\nGet-Content -LiteralPath 'notiz.txt'", T("Ticket offen", "Ticket offen"), T("Backup OK", "Backup OK")),
        A("backup", "23 · Backup im Übungsordner", "Schreibe die Eingabe nach quelle.txt, kopiere sie nach backup.txt und gib den Inhalt der Kopie aus. Nur relative Pfade im temporären Arbeitsordner nutzen.", "# Quelle und Kopie anlegen\n", "Set-Content, Copy-Item, Get-Content mit -LiteralPath. Genau die zwei vorgegebenen Dateinamen verwenden.", "Set-Content -LiteralPath \"quelle.txt\" -Value $env:LAB_INPUT\nCopy-Item -LiteralPath \"quelle.txt\" -Destination \"backup.txt\"\nGet-Content -LiteralPath \"backup.txt\"", T("Backup Test", "Backup Test"), T("Konfiguration 2", "Konfiguration 2")),
        A("hash", "24 · Integrität prüfen", "Schreibe Eingabe in original.txt, kopiere nach kopie.txt, berechne SHA256 beider Dateien und gib Gleich aus, wenn die Hashes übereinstimmen.", "# Nur die beiden festen Dateinamen im Übungsordner verwenden.\n", "Get-FileHash liefert den Hash, sofern das Cmdlet verfügbar ist. Alternativ: SHA256.Create() und ComputeHash() mit den Dateibytes.", "Set-Content -LiteralPath \"original.txt\" -Value $env:LAB_INPUT\nCopy-Item -LiteralPath \"original.txt\" -Destination \"kopie.txt\"\n$sha = [System.Security.Cryptography.SHA256]::Create()\ntry {\n    $a = $sha.ComputeHash([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath \"original.txt\").Path))\n    $b = $sha.ComputeHash([IO.File]::ReadAllBytes((Resolve-Path -LiteralPath \"kopie.txt\").Path))\n    if ([Convert]::ToBase64String($a) -eq [Convert]::ToBase64String($b)) { \"Gleich\" }\n} finally { $sha.Dispose() }", T("Konfig", "Gleich"), T("andere Daten", "Gleich")),
        A("json", "25 · JSON", "Lies aus der JSON-Eingabe das Feld hostname und gib den Wert aus.",
            "$json = $env:LAB_INPUT\n", "ConvertFrom-Json wandelt JSON in ein PowerShell-Objekt um.",
            "($env:LAB_INPUT | ConvertFrom-Json).hostname", T("{\"hostname\":\"server01\"}", "server01"), T("{\"hostname\":\"router\"}", "router")),
        A("csv", "26 · CSV", "Die Eingabe ist CSV mit den Spalten Name und Abteilung. Gib die Namen aller Mitarbeiter der IT aus, jeweils eine Zeile.",
            "$daten = $env:LAB_INPUT | ConvertFrom-Csv\n", "Where-Object { $_.Abteilung -eq 'IT' } | Select-Object -ExpandProperty Name",
            "$daten = $env:LAB_INPUT | ConvertFrom-Csv\n$daten | Where-Object { $_.Abteilung -eq 'IT' } | Select-Object -ExpandProperty Name", T("Name,Abteilung\nAda,IT\nBen,HR\nCem,IT", "Ada\nCem"), T("Name,Abteilung\nMia,HR", "")),
        A("inventory", "27 · Inventar filtern", "CSV mit Host und FreeGB. Gib Hosts mit weniger als 15 GB frei aufsteigend nach Host aus. Werte numerisch vergleichen.", "$pcs = $env:LAB_INPUT | ConvertFrom-Csv\n", "Where-Object mit [int]$_.FreeGB, Sort-Object Host, Select-Object -ExpandProperty Host.", "$pcs = $env:LAB_INPUT | ConvertFrom-Csv\n$pcs | Where-Object { [int]$_.FreeGB -lt 15 } | Sort-Object Host | Select-Object -ExpandProperty Host", T("Host,FreeGB\nC,10\nA,5\nB,100", "A\nC"), T("Host,FreeGB\nA,15", "")),
        A("process", "28 · Prozesse abfragen", "Finde den aktuell ausführenden PowerShell-Prozess mit Get-Process -Id $PID. Prüfe, ob er existiert, und gib dann Gefunden aus. Es werden keine Prozesse beendet.",
            "# $PID ist die ID dieser PowerShell-Sitzung.\n", "if (Get-Process -Id $PID -ErrorAction SilentlyContinue) { 'Gefunden' }",
            "if (Get-Process -Id $PID -ErrorAction SilentlyContinue) { 'Gefunden' }", T("", "Gefunden")),
        A("services", "29 · Dienste abfragen", "Zähle mit Get-Service und Measure-Object die auf diesem Windows-PC vorhandenen Dienste. Gib Dienste vorhanden aus, wenn die Anzahl größer als null ist. Dienste werden nicht verändert.",
            "# Nur lesender Zugriff.\n", "$anzahl = (Get-Service | Measure-Object).Count; if ($anzahl -gt 0) { 'Dienste vorhanden' }",
            "$anzahl = (Get-Service | Measure-Object).Count\nif ($anzahl -gt 0) { 'Dienste vorhanden' }", T("", "Dienste vorhanden")),
        A("ip", "30 · IPv4 validieren", "Prüfe eine IPv4-Adresse. Nur vier dezimale Oktette zwischen 0 und 255 akzeptieren. Gib IPv4 oder Ungültig aus. Keine Netzwerkabfrage.", "$teile = $env:LAB_INPUT -split \"\\.\"\n", "Prüfe Count, Muster ^[0-9]{1,3}$ und den numerischen Bereich.", "$teile = $env:LAB_INPUT -split \"\\.\"\n$ungueltig = @($teile | Where-Object { $_ -notmatch \"^[0-9]{1,3}$\" -or [int]$_ -gt 255 })\nif ($teile.Count -eq 4 -and $ungueltig.Count -eq 0) { \"IPv4\" } else { \"Ungültig\" }", T("192.168.1.1", "IPv4"), T("10.0.0.256", "Ungültig"), T("abc.0.0.1", "Ungültig")),
        A("apipa", "31 · Netzwerkdiagnose: APIPA", "Eingabe ist eine gültige IPv4-Adresse. Gib APIPA bei 169.254.x.x, sonst Andere aus. Eine APIPA-Adresse kann auf nicht erreichbares DHCP hindeuten.", "$ip = $env:LAB_INPUT\n", "-like \"169.254.*\" prüft den Anfang.", "if ($env:LAB_INPUT -like \"169.254.*\") { \"APIPA\" } else { \"Andere\" }", T("169.254.10.2", "APIPA"), T("192.168.0.1", "Andere"), T("169.253.1.1", "Andere")),
        A("dns", "32 · DNS-Diagnose (Simulation)", "CSV mit Host,IP (leeres IP-Feld = keine Auflösung). Gib nicht aufgelöste Hosts aus. Keine externen DNS-Anfragen.", "$dns = $env:LAB_INPUT | ConvertFrom-Csv\n", "[string]::IsNullOrWhiteSpace($_.IP) prüft das leere Feld.", "$dns = $env:LAB_INPUT | ConvertFrom-Csv\n$dns | Where-Object { [string]::IsNullOrWhiteSpace($_.IP) } | Select-Object -ExpandProperty Host", T("Host,IP\nDC01,10.0.0.1\nNAS,", "NAS"), T("Host,IP\nNAS,10.0.0.2", "")),
        A("connect", "33 · Verbindungstest (Simulation)", "CSV mit Host,DNS,TCP (true/false). Gib für jeden Host mit DNS=false DNS-Fehler, sonst bei TCP=false Port nicht erreichbar, sonst OK aus: HOST: STATUS.", "$daten = $env:LAB_INPUT | ConvertFrom-Csv\n", "CSV liefert Strings, nicht bool. Vergleiche mit \"true\".", "$daten = $env:LAB_INPUT | ConvertFrom-Csv\nforeach ($pc in $daten) { $status = if ($pc.DNS -ne \"true\") { \"DNS-Fehler\" } elseif ($pc.TCP -ne \"true\") { \"Port nicht erreichbar\" } else { \"OK\" }; \"$($pc.Host): $status\" }", T("Host,DNS,TCP\nDC,true,true\nNAS,true,false\nPC,false,false", "DC: OK\nNAS: Port nicht erreichbar\nPC: DNS-Fehler"), T("Host,DNS,TCP\nPC,false,true", "PC: DNS-Fehler")),
        A("events", "34 · Ereignisprotokoll (Simulation)", "CSV mit Id,Level,Message. Gib Meldungen mit Level Error aus. Kein Zugriff auf echte Ereignisprotokolle.", "$ereignisse = $env:LAB_INPUT | ConvertFrom-Csv\n", "Where-Object Level -eq Error und Select-Object -ExpandProperty Message.", "$ereignisse = $env:LAB_INPUT | ConvertFrom-Csv\n$ereignisse | Where-Object Level -eq Error | Select-Object -ExpandProperty Message", T("Id,Level,Message\n1,Info,Start\n2,Error,Dienst fehlt\n3,Error,Timeout", "Dienst fehlt\nTimeout"), T("Id,Level,Message\n1,Info,OK", "")),
        A("ad", "35 · Benutzerverwaltung (Simulation)", "Die JSON-Eingabe simuliert AD-Benutzer mit Name und Enabled. Gib nur die Namen deaktivierter Konten aus. Es wird kein echtes Active Directory verändert.",
            "$benutzer = $env:LAB_INPUT | ConvertFrom-Json\n", "Where-Object { -not $_.Enabled } | Select-Object -ExpandProperty Name",
            "$benutzer = $env:LAB_INPUT | ConvertFrom-Json\n$benutzer | Where-Object { -not $_.Enabled } | Select-Object -ExpandProperty Name", T("[{\"Name\":\"Ada\",\"Enabled\":true},{\"Name\":\"Ben\",\"Enabled\":false}]", "Ben"), T("[{\"Name\":\"Cem\",\"Enabled\":true}]", "")),
        A("groups", "36 · Gruppenmitgliedschaft (Simulation)", "CSV mit User,Group. Gib User der Gruppe Admins sortiert aus. Nur Beispieldaten, keine Benutzer oder Gruppen verändern.", "$gruppen = $env:LAB_INPUT | ConvertFrom-Csv\n", "Filtern, sortieren, dann Eigenschaft expandieren.", "$gruppen = $env:LAB_INPUT | ConvertFrom-Csv\n$gruppen | Where-Object Group -eq Admins | Sort-Object User | Select-Object -ExpandProperty User", T("User,Group\nZoe,Admins\nBen,Users\nAda,Admins", "Ada\nZoe"), T("User,Group\nBen,Users", "")),
        A("plan", "37 · Dienständerung planen (Simulation)", "JSON-Liste mit Name und Status. Für jeden Stopped-Dienst gib PLAN: NAME starten aus. Es darf kein Dienst gestartet werden. Ein Plan ist keine Änderung.", "$dienste = $env:LAB_INPUT | ConvertFrom-Json\n", "Where-Object Status -eq Stopped und ForEach-Object.", "$dienste = $env:LAB_INPUT | ConvertFrom-Json\n$dienste | Where-Object Status -eq Stopped | ForEach-Object { \"PLAN: $($_.Name) starten\" }", T("[{\"Name\":\"Spooler\",\"Status\":\"Stopped\"},{\"Name\":\"DNS\",\"Status\":\"Running\"}]", "PLAN: Spooler starten"), T("[{\"Name\":\"DNS\",\"Status\":\"Running\"}]", "")),
        A("project", "38 · Praxis: Log-Auswertung", "Lies eine kommagetrennte Liste von Log-Leveln. Zähle ERROR-Einträge mit Where-Object und Measure-Object. Gib Fehler: X aus.",
            "$level = $env:LAB_INPUT -split ','\n", "$n = ($level | Where-Object { $_ -eq 'ERROR' } | Measure-Object).Count",
            "$level = $env:LAB_INPUT -split ','\n$n = ($level | Where-Object { $_ -eq 'ERROR' } | Measure-Object).Count\n\"Fehler: $n\"", T("INFO,ERROR,WARN,ERROR", "Fehler: 2"), T("INFO,WARN", "Fehler: 0"), T("ERROR", "Fehler: 1")),
        A("report", "39 · Praxisprojekt: Supportreport", "CSV mit Host,FreeGB,Status. Gib zuerst Offline: Anzahl, dann Speicherwarnungen: Anzahl (weniger als 10 GB) aus. Zähle unabhängig voneinander.", "$pcs = $env:LAB_INPUT | ConvertFrom-Csv\n", "@(...).Count zählt auch null oder einen Treffer zuverlässig.", "$pcs = $env:LAB_INPUT | ConvertFrom-Csv\n$offline = @($pcs | Where-Object Status -eq Offline).Count\n$warn = @($pcs | Where-Object { [int]$_.FreeGB -lt 10 }).Count\n\"Offline: $offline\"\n\"Speicherwarnungen: $warn\"", T("Host,FreeGB,Status\nA,5,Offline\nB,10,Online\nC,2,Online", "Offline: 1\nSpeicherwarnungen: 2"), T("Host,FreeGB,Status\nA,50,Online", "Offline: 0\nSpeicherwarnungen: 0"))
    ];
}

