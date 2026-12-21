# DEV Suite

Windows-Startplatz für die IT-Lernprogramme von Gering Digital.

**Entwickler:** Willi Gering, Gering Digital  
**Lizenz:** MIT-Lizenz  
**Sichtbarer Name:** DEV Suite  
**Technische IDs bleiben:** `LabSuite.exe`, Registry-Schlüssel `LabSuite`, `%AppData%\LabSuite`, Repository `willigering/LabSuite`, Release-Dateien `LabSuite-Setup.exe` und `LabSuite-Windows.zip`. So aktualisiert eine bestehende Installation am selben Ort. Die Startmenü-Verknüpfung heißt ab 0.2.0 „DEV Suite“; die alte Verknüpfung „Gering Digital Lab Suite“ wird beim Update entfernt. Ab 0.2.1 öffnet ein stilles Suite-Update das Fenster nach dem Setup wieder.

## Labs

| Karte | Programm | Release |
| --- | --- | --- |
| JSLab | JSLab | willigering/JSLab |
| PythonLab | PythonLab | willigering/PythonLab |
| C#Lab | SharpLab (ein Programm, eine Karte) | willigering/SharpLab |
| PowerShellLab | PowerShellLab | willigering/LabSuite (eigenständiger Installer) |
| SQLLab | SQLLab | willigering/SQLLab |
| NetLab | NetLab | willigering/NetLab |
| LinuxLab | LinuxLab | willigering/LinuxLab |
| FixLab | FixLab | willigering/FixLab |

Ein weiteres Lernprogramm kommt als Eintrag in `src/LabSuite.Kern/Katalog.cs` dazu.

Ein portabler Ordner wird nur über die manuelle Dateiauswahl gespeichert. Die Datei muss den erwarteten Exe-Namen tragen. Die Suite löscht oder überschreibt dabei keine fremden Dateien. Eine verwaltete Installation hat Vorrang.

## Bauen

```powershell
dotnet test "D:\APP DEV GROK\LabSuite\LabSuite.sln" -c Release
powershell -File "D:\APP DEV GROK\LabSuite\installer\release-bauen.ps1"
```


## Lernstand & Synchronisation

Die DEV Suite speichert den gewählten Basisordner pro Windows-Profil unter
`%LocalAppData%\GeringDigital\LabSuite\lernstand.json`. Unter **Lernstand & Synchronisation**
kannst du ihn im Dashboard oder in den Einstellungen ändern. OneDrive wird vorgeschlagen,
wenn es erkannt wird. Für mehrere Rechner wähle den jeweiligen lokalen Sync-Ordner auf jedem Rechner.

Module lesen die Einstellung beim Start. Jedes Modul verwendet seinen eigenen Unterordner.
Beim Wechsel wird vorhandener Fortschritt in ein leeres Ziel kopiert. Existiert dort bereits
eine Datei, lädt das Modul diese und lässt die bisherige Datei an ihrem Ort. Starte laufende
Module nach einer Änderung neu.

Für neue Module dient `GlobalerLernstand.cs` als gemeinsame Implementierung. Beim Start
`Ermitteln` mit einer stabilen Modulkennung, dem bisherigen Dateipfad und dem lokalen
Fallback aufrufen. Lese und schreibe während der Sitzung über den zurückgegebenen Dateipfad.
`Hinweis` informiert über einen Fallback oder einen bereits vorhandenen Stand am Ziel.

## PowerShellLab

PowerShellLab ist ein separat installierbarer Windows-Trainer mit 39 Lernaufgaben, Syntax-Highlighting, Zeilennummern und Testauswertung. Die Suite lädt sein Setup aus demselben Release wie ihr eigenes Setup. Windows PowerShell 5.1 wird automatisch erkannt; PowerShell 7 kann alternativ ausgewählt werden. Übungsskripte laufen in temporären Arbeitsordnern mit den Benutzerrechten des angemeldeten Benutzers, nicht in einer Sandbox. Nur vertrauten Code ausführen. Gemeinsamer DEV-Suite-Lernstand unter PowerShellLab. Übungen zu Active Directory simulieren die Verwaltung von Benutzerobjekten ohne Änderungen an einem echten Verzeichnisdienst.

