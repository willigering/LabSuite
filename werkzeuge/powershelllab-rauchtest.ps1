param([Parameter(Mandatory=$true)][string]$Setup)
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:TEMP ("PowerShellLab-Test-" + [Guid]::NewGuid().ToString("N"))
$registry = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PowerShellLab"
$p = $null
try {
    $installer = Start-Process -FilePath $Setup -ArgumentList "/S /D=$root" -Wait -PassThru
    if ($installer.ExitCode -ne 0) { throw "PowerShellLab Setup: $($installer.ExitCode)" }
    $exe = Join-Path $root "PowerShellLab.exe"
    if (-not (Test-Path $exe)) { throw "PowerShellLab.exe fehlt" }
    if (-not (Test-Path (Join-Path $root "LICENSE-AvalonEdit.txt"))) { throw "AvalonEdit-Lizenz fehlt" }
    $info = Get-ItemProperty $registry
    if ($info.InstallLocation -ne $root) { throw "InstallLocation stimmt nicht" }
    if ($info.DisplayVersion -ne (Get-Item $exe).VersionInfo.ProductVersion.Split('+')[0]) { throw "Version in Registry stimmt nicht" }
    $p = Start-Process -FilePath $exe -PassThru
    $limit = (Get-Date).AddSeconds(40)
    do {
        Start-Sleep -Milliseconds 500
        $p.Refresh()
        if ($p.HasExited) { throw "PowerShellLab beendet sich beim Start: $($p.ExitCode)" }
    } until ($p.MainWindowHandle -ne 0 -or (Get-Date) -ge $limit)
    if ($p.MainWindowHandle -eq 0) { throw "PowerShellLab-Fenster erscheint nicht" }
    $p.CloseMainWindow() | Out-Null
    if (-not $p.WaitForExit(10000)) { throw "PowerShellLab schließt nicht" }
    $uninst = Start-Process -FilePath (Join-Path $root "Uninstall.exe") -ArgumentList "/S" -Wait -PassThru
    if ($uninst.ExitCode -ne 0 -or (Test-Path $exe) -or (Test-Path $registry)) { throw "Deinstallation fehlgeschlagen" }
    Write-Output "PowerShellLab Setup, Start und Deinstallation erfolgreich"
} finally {
    if ($null -ne $p -and -not $p.HasExited) { Stop-Process -Id $p.Id -Force }
    if (Test-Path $root) { Remove-Item $root -Recurse -Force }
}

