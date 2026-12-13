using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace LabSuite;

/// <summary>
/// Startet das bereits geprüfte Setup erst, nachdem diese Suite beendet ist, und öffnet danach die installierte EXE.
/// Pfade liegen in Umgebungsvariablen, damit keine Codepage und kein <c>start /D</c> die NSIS-Argumente verändert.
/// </summary>
public static class SuiteUpdateStart
{
    public const string SkriptDateiName = "suite-update.ps1";

    public static readonly string Skript =
@"$ErrorActionPreference = 'Continue'
$logDir = Join-Path $env:APPDATA 'LabSuite'
try { New-Item -ItemType Directory -Force -Path $logDir | Out-Null } catch {}
$log = Join-Path $logDir 'update.log'
function Write-Log([string]$line) {
  try { Add-Content -LiteralPath $log -Value ((Get-Date -Format 's') + ' ' + $line) -Encoding UTF8 } catch {}
}
Write-Log 'Warter gestartet'
$procId = 0
if ($env:LABSUITE_PID -match '^\d+$') { $procId = [int]$env:LABSUITE_PID }
$deadline = (Get-Date).AddSeconds(60)
while ($procId -gt 0 -and (Get-Date) -lt $deadline) {
  $running = Get-Process -Id $procId -ErrorAction SilentlyContinue
  if (-not $running) { break }
  Start-Sleep -Seconds 1
}
Start-Sleep -Seconds 2
$setupFile = $env:LABSUITE_SETUP
$setupArgs = $env:LABSUITE_ARGS
$appFile = $env:LABSUITE_EXE
$exit = -1
if ($setupFile -and (Test-Path -LiteralPath $setupFile)) {
  try {
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $setupFile
    if ($setupArgs) { $psi.Arguments = $setupArgs }
    $psi.UseShellExecute = $true
    $setupProc = [System.Diagnostics.Process]::Start($psi)
    if ($setupProc) {
      $setupProc.WaitForExit()
      $exit = $setupProc.ExitCode
      Write-Log ('Setup beendet ' + $exit)
    } else {
      Write-Log 'Setup ohne Prozess'
    }
  } catch {
    Write-Log ('Setup-Start fehlgeschlagen ' + $_.Exception.Message)
  }
} else {
  Write-Log 'Setup-Datei fehlt'
}
$installiert = ''
if ($appFile -and (Test-Path -LiteralPath $appFile)) {
  try { $installiert = (Get-Item -LiteralPath $appFile).VersionInfo.ProductVersion } catch {}
}
$erwartet = $env:LABSUITE_VERSION
$gleich = $false
if ($installiert -and $erwartet) {
  try { $gleich = ([version]($installiert -replace '[^0-9.].*$','')).ToString(3) -eq ([version]$erwartet).ToString(3) } catch {}
}
$ok = ($exit -eq 0) -and $gleich
Write-Log ('Ergebnis ok=' + $ok + ' installiert=' + $installiert + ' erwartet=' + $erwartet)
try {
  $status = [ordered]@{ Erfolg = $ok; ExitCode = $exit; Erwartet = $erwartet; Installiert = $installiert; Zeit = (Get-Date -Format 's') }
  $statusFile = Join-Path $logDir 'update-status.json'
  if ($ok) { Remove-Item -LiteralPath $statusFile -ErrorAction SilentlyContinue }
  else { ($status | ConvertTo-Json) | Set-Content -LiteralPath $statusFile -Encoding UTF8 }
} catch { Write-Log ('Status nicht geschrieben ' + $_.Exception.Message) }
try { if ($setupFile) { Remove-Item -LiteralPath (Split-Path -Parent $setupFile) -Recurse -Force -ErrorAction SilentlyContinue } } catch {}
if ($appFile -and (Test-Path -LiteralPath $appFile)) {
  try {
    $app = New-Object System.Diagnostics.ProcessStartInfo
    $app.FileName = $appFile
    $app.UseShellExecute = $true
    [void][System.Diagnostics.Process]::Start($app)
    Write-Log 'Suite gestartet'
  } catch {
    Write-Log ('Suite-Start fehlgeschlagen ' + $_.Exception.Message)
  }
} else {
  Write-Log 'Suite-EXE fehlt'
}
";

    public static string SchreibeSkript(string ordner)
    {
        Directory.CreateDirectory(ordner);
        var pfad = Path.Combine(ordner, SkriptDateiName);
        File.WriteAllText(pfad, Skript, new UTF8Encoding(true));
        return pfad;
    }

    public static bool PfadeTragbar(string setup, string exe, string argumente)
    {
        return Tragbar(setup) && Tragbar(exe) && argumente != null && argumente.IndexOfAny(new[] { '\r', '\n', '"' }) < 0;
    }

    public static ProcessStartInfo Prozess(string skriptPfad, int pid, string setup, string argumente, string exe, string erwarteteVersion = "")
    {
        var start = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + skriptPfad + "\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        start.Environment["LABSUITE_PID"] = pid.ToString(CultureInfo.InvariantCulture);
        start.Environment["LABSUITE_SETUP"] = setup ?? "";
        start.Environment["LABSUITE_ARGS"] = argumente ?? "";
        start.Environment["LABSUITE_EXE"] = exe ?? "";
        start.Environment["LABSUITE_VERSION"] = Versionen.OhneV(erwarteteVersion ?? "");
        return start;
    }

    private static bool Tragbar(string pfad)
    {
        if (string.IsNullOrWhiteSpace(pfad))
            return false;
        return pfad.IndexOfAny(new[] { '\r', '\n', '"' }) < 0;
    }
}
