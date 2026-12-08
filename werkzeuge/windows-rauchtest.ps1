# Prüft die DEV Suite auf einem echten Windows: Update der Suite, Update einer vorhandenen Lern-App an ihrem
# eigenen Ort (mit Leerzeichen im Pfad), Neuinstallation in den gewählten Installationsort, Deinstallation.
param(
  [Parameter(Mandatory)] [string]$Setup,
  [Parameter(Mandatory)] [string]$Zip,
  [Parameter(Mandatory)] [string]$AltesSetup,
  [string]$AltesSqlLab,
  [string]$Bilder = 'rauchtest',
  [switch]$VeroeffentlichtesSuiteUpdate
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, UIAutomationClient, UIAutomationTypes
New-Item -ItemType Directory -Force $Bilder | Out-Null
$basis = Join-Path $env:RUNNER_TEMP 'Suite Test'
$suite = Join-Path $basis 'DEV Suite'
$apps = Join-Path $basis 'Lern Programme'
$sqlAlt = Join-Path $basis 'Eigener Ort\SQLLab'
New-Item -ItemType Directory -Force $basis, $apps | Out-Null
$script:n = 1

function Pruefe($bedingung, $text) {
  if (-not $bedingung) { Foto 'fehler'; Bilder-Ausgeben; throw "FEHLER: $text" }
  Write-Host "OK: $text"
}
function Foto($name) {
  $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
  $bild = New-Object System.Drawing.Bitmap $b.Width, $b.Height
  $g = [System.Drawing.Graphics]::FromImage($bild); $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
  $bild.Save((Join-Path $Bilder "$($script:n)-$name.png")); $g.Dispose(); $bild.Dispose(); $script:n++
}
function Bilder-Ausgeben {
  foreach ($datei in Get-ChildItem $Bilder -Filter *.png) {
    $quelle = [System.Drawing.Image]::FromFile($datei.FullName)
    $klein = New-Object System.Drawing.Bitmap $quelle, 900, ([int](900 * $quelle.Height / $quelle.Width))
    $ms = New-Object System.IO.MemoryStream
    $klein.Save($ms, [System.Drawing.Imaging.ImageFormat]::Jpeg)
    Write-Host "BILD:$($datei.BaseName):$([Convert]::ToBase64String($ms.ToArray()))"
    $quelle.Dispose(); $klein.Dispose()
  }
}
function Installiere($exe, $argumente) {
  # Kein -Wait: das würde auch auf die Suite warten, die der stille Installer selbst startet.
  $p = Start-Process $exe -ArgumentList $argumente -PassThru
  $null = $p.Handle
  Pruefe ($p.WaitForExit(600000)) "$(Split-Path $exe -Leaf) kommt zum Ende"
  Pruefe ($p.ExitCode -eq 0) "$(Split-Path $exe -Leaf) $argumente beendet mit 0"
}
function Starte($exe) {
  $p = Start-Process $exe -PassThru
  for ($i = 0; $i -lt 60; $i++) { Start-Sleep 1; $p.Refresh(); if ($p.HasExited -or $p.MainWindowHandle -ne 0) { break } }
  Pruefe (-not $p.HasExited -and $p.MainWindowHandle -ne 0) 'DEV Suite zeigt ein Fenster'
  return $p
}
function SelbstGestartet {
  Pruefe (Warte 60 { $s = Get-Process LabSuite -ErrorAction SilentlyContinue; $s -and ($s | Select-Object -First 1).MainWindowHandle -ne 0 }) 'stille Installation startet die Suite wieder'
  return (Get-Process LabSuite | Select-Object -First 1)
}
function Beende($p) {
  [void]$p.CloseMainWindow()
  Pruefe ($p.WaitForExit(20000)) 'DEV Suite schließt sich'
}
function Knoepfe($p, $name) {
  $fenster = [System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
  $und = New-Object System.Windows.Automation.AndCondition(
    (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $name)),
    (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)))
  return @($fenster.FindAll([System.Windows.Automation.TreeScope]::Descendants, $und))
}
function Warte($sekunden, [scriptblock]$bis) {
  for ($i = 0; $i -lt $sekunden; $i++) { if (& $bis) { return $true }; Start-Sleep 1 }
  return $false
}
function Druecke($knopf) { $knopf.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }
function Dateiversion($exe) { if (Test-Path $exe) { ((Get-Item $exe).VersionInfo.ProductVersion -split '\+')[0] } else { '' } }

function UiElement($p, $name) {
  $fenster = [System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
  $nameFilter = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $name)
  return $fenster.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $nameFilter)
}

if ($VeroeffentlichtesSuiteUpdate) {
  Installiere $AltesSetup "/S /D=$suite"
  $p = SelbstGestartet
  $exe = Join-Path $suite 'LabSuite.exe'
  $soll = Dateiversion $Setup
  Pruefe (Warte 90 { $k = Knoepfe $p 'Suite aktualisieren'; $k.Count -eq 1 -and $k[0].Current.IsEnabled }) 'Vorversion bietet das veröffentlichte Suite-Update an'
  Druecke (Knoepfe $p 'Suite aktualisieren')[0]
  $prozess = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ProcessIdProperty, $p.Id)
  $okName = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, 'Aktualisieren')
  $typ = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)
  $okFilter = New-Object System.Windows.Automation.AndCondition($okName, $typ)
  $desktop = [System.Windows.Automation.AutomationElement]::RootElement
  function UpdateBestaetigung {
    foreach ($fenster in $desktop.FindAll([System.Windows.Automation.TreeScope]::Children, $prozess)) {
      $knopf = $fenster.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $okFilter)
      if ($knopf -and $knopf.Current.IsEnabled -and -not $knopf.Current.IsOffscreen) { return $knopf }
    }
  }
  Pruefe (Warte 30 { $null -ne (UpdateBestaetigung) }) 'Bestätigung für das Suite-Update erscheint'
  Druecke (UpdateBestaetigung)
  Pruefe (Warte 300 { (Dateiversion $exe) -eq $soll }) 'Auto-Updater installiert das veröffentlichte Paket'
  $p = SelbstGestartet
  Pruefe (Warte 60 { $k = Knoepfe $p 'Suite aktualisieren'; $k.Count -eq 1 -and -not $k[0].Current.IsEnabled }) 'Suite-Update ist nach dem Neustart inaktiv'
  Beende $p
  return
}

# 1. Vorherige DEV Suite und eine ältere SQLLab-Version an einem eigenen Ort
Installiere $AltesSetup "/S /D=$suite"
Beende (SelbstGestartet)
Installiere $AltesSqlLab "/S /D=$sqlAlt"
$sqlExe = Join-Path $sqlAlt 'SQLLab.exe'
$altVersion = Dateiversion $sqlExe
Write-Host "SQLLab vorher: $altVersion"

$einstellungen = Join-Path $env:APPDATA 'LabSuite\einstellungen.json'
New-Item -ItemType Directory -Force (Split-Path $einstellungen) | Out-Null
@{ installationsOrt = $apps; updateBeimStart = $true } | ConvertTo-Json | Set-Content $einstellungen -Encoding utf8

# 2. Update der Suite über die alte Fassung
Installiere $Setup '/S'
$exe = Join-Path $suite 'LabSuite.exe'
Pruefe (Test-Path $exe) 'Suite bleibt im gewählten Ordner'
Write-Host "Suite: $(Dateiversion $exe)"
Pruefe ((Get-Content $einstellungen -Raw | ConvertFrom-Json).installationsOrt -eq $apps) 'Einstellungen bleiben beim Update erhalten'

# 3. Updateerkennung und "Alle aktualisieren"
$p = SelbstGestartet
Pruefe (Warte 60 { $k = Knoepfe $p 'Alle aktualisieren'; $k.Count -eq 1 -and $k[0].Current.IsEnabled }) 'Update erkannt: "Alle aktualisieren" ist aktiv'
$auswahlName = 'Art des Lernstand-Ordners'
Pruefe (-not (UiElement $p $auswahlName)) 'Anwendungsübersicht zeigt keine Lernstand-Verwaltung'
(UiElement $p 'Lernstand').GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
Pruefe (Warte 10 { $null -ne (UiElement $p $auswahlName) }) 'Lernstand öffnet den globalen Speicherort'
$auswahl = UiElement $p $auswahlName
$auswahl.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Expand()
Pruefe ($auswahl.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Current.ExpandCollapseState -eq 'Expanded') 'Lernstand-Auswahl lässt sich öffnen'
Foto 'lernstand'
$auswahl.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern).Collapse()
(UiElement $p 'Alle Apps').GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
Foto 'update-erkannt'
Druecke (Knoepfe $p 'Alle aktualisieren')[0]
Pruefe (Warte 600 { (Dateiversion $sqlExe) -ne $altVersion -and (Dateiversion $sqlExe) -ne '' }) 'SQLLab wurde an seinem bisherigen Ort aktualisiert'
Write-Host "SQLLab nachher: $(Dateiversion $sqlExe)"
Pruefe (-not (Test-Path (Join-Path $apps 'SQLLab'))) 'keine zweite SQLLab-Kopie im Installationsort'
Pruefe (Warte 60 { $k = Knoepfe $p 'Alle aktualisieren'; $k.Count -eq 1 -and -not $k[0].Current.IsEnabled }) 'ohne offene Updates ist "Alle aktualisieren" inaktiv'
Foto 'aktuell'

# 4. Neuinstallation der ersten nicht installierten App
$installieren = Knoepfe $p 'Installieren'
Pruefe ($installieren.Count -ge 1) "Knopf Installieren vorhanden ($($installieren.Count))"
Druecke $installieren[0]
Pruefe (Warte 900 { @(Get-ChildItem $apps -Recurse -Depth 1 -Filter *Lab.exe -ErrorAction SilentlyContinue).Count -ge 1 }) 'neue App liegt im gewählten Installationsort'
$neu = @(Get-ChildItem $apps -Recurse -Depth 1 -Filter *Lab.exe)[0]
Write-Host "Neu installiert: $($neu.FullName) $(Dateiversion $neu.FullName)"
# Karten unterhalb des sichtbaren Bereichs meldet UIAutomation nicht, daher zählt die Statuszeile.
$beide = Warte 120 {
  $f = [System.Windows.Automation.AutomationElement]::FromHandle($p.MainWindowHandle)
  @($f.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition) | Where-Object { $_.Current.Name -like '2 von 5 Anwendungen installiert*' }).Count -ge 1
}
Pruefe $beide 'die Suite zeigt beide Apps als installiert'
foreach ($datei in @($sqlExe, $neu.FullName)) {
  $app = Start-Process $datei -PassThru
  Pruefe (Warte 90 { $app.Refresh(); $app.MainWindowHandle -ne 0 }) "$(Split-Path $datei -Leaf) startet"
  Stop-Process -Id $app.Id -Force
}
Foto 'installiert'
Beende $p
$log = Join-Path $env:APPDATA 'LabSuite\fehler.log'
if (Test-Path $log) { Get-Content $log | Write-Host }
Pruefe (-not (Test-Path $log)) 'kein Fehlerprotokoll'

# 5. Portable Fassung, Deinstallation der Suite
$portabel = Join-Path $basis 'portabel'
Expand-Archive $Zip $portabel -Force
$p = Starte (Join-Path $portabel 'LabSuite.exe'); Start-Sleep 5; Beende $p
Installiere (Join-Path $suite 'Uninstall.exe') '/S'
Pruefe (Warte 30 { -not (Test-Path $exe) }) 'Deinstallation entfernt die Suite'
Pruefe ((Test-Path $sqlExe) -and (Test-Path $neu.FullName)) 'Lern-Apps bleiben installiert'

foreach ($f in @($Setup, $Zip)) {
  $soll = ((Get-Content "$f.sha256" -Raw).Trim() -split '\s+')[0]
  Pruefe ((Get-FileHash $f -Algorithm SHA256).Hash -eq $soll) "Prüfsumme von $(Split-Path $f -Leaf) stimmt"
}
Bilder-Ausgeben
