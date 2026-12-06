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
| SQLLab | SQLLab | willigering/SQLLab |
| NetLab | NetLab | willigering/NetLab |

Ein weiteres Lernprogramm kommt als Eintrag in `src/LabSuite.Kern/Katalog.cs` dazu.

Ein portabler Ordner wird nur über die manuelle Dateiauswahl gespeichert. Die Datei muss den erwarteten Exe-Namen tragen. Die Suite löscht oder überschreibt dabei keine fremden Dateien. Eine verwaltete Installation hat Vorrang.

## Bauen

```powershell
dotnet test "D:\APP DEV GROK\LabSuite\LabSuite.sln" -c Release
powershell -File "D:\APP DEV GROK\LabSuite\installer\release-bauen.ps1"
```
