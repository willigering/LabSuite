# Gering Digital Lab Suite

Gemeinsamer Windows-Startplatz für die IT-Lernprogramme von Gering Digital.

**Entwickler:** Willi Gering, Gering Digital  
**Lizenz:** MIT-Lizenz

## Labs

| Karte | Programm | Release |
| --- | --- | --- |
| JSLab | JSLab | willigering/JSLab |
| PythonLab | PythonLab | willigering/PythonLab |
| C#Lab | SharpLab (ein Programm, eine Karte) | willigering/SharpLab |
| SQLLab | SQLLab | erscheint, sobald ein Release liegt |

Ein weiteres Lernprogramm kommt als Eintrag in `src/LabSuite.Kern/Katalog.cs` dazu.

## Bauen

```powershell
dotnet test "D:\APP DEV GROK\LabSuite\LabSuite.sln" -c Release
powershell -File "D:\APP DEV GROK\LabSuite\installer\release-bauen.ps1"
```
