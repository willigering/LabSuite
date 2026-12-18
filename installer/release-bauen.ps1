$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $root "src\LabSuite\LabSuite.csproj"
$text = Get-Content $csproj -Raw
if ($text -notmatch '<Version>([^<]+)</Version>') { throw "Version fehlt" }
$version = $Matches[1].Trim()
$publish = Join-Path $root "publish"
$release = Join-Path $root "release"
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
New-Item -ItemType Directory -Path $publish -Force | Out-Null
dotnet publish $csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish fehlgeschlagen" }
Copy-Item (Join-Path $root "src\LabSuite\Ressourcen\app.ico") (Join-Path $publish "app.ico") -Force
Copy-Item (Join-Path $root "LIESMICH.txt") (Join-Path $publish "LIESMICH.txt") -Force
Copy-Item (Join-Path $root "LICENSE") (Join-Path $publish "LICENSE") -Force
Copy-Item (Join-Path $root "THIRD-PARTY-NOTICES.txt") (Join-Path $publish "THIRD-PARTY-NOTICES.txt") -Force
$lizenz = [IO.File]::ReadAllText((Join-Path $root "LICENSE")) -replace "(?<!`r)`n", "`r`n"
$utf8bom = New-Object System.Text.UTF8Encoding $true
[IO.File]::WriteAllText((Join-Path $publish "LICENSE-crlf.txt"), $lizenz, $utf8bom)
New-Item -ItemType Directory -Path $release -Force | Out-Null
$zip = Join-Path $release "LabSuite-Windows.zip"
$setup = Join-Path $release "LabSuite-Setup.exe"
if (Test-Path $zip) { Remove-Item $zip -Force }
$packen = Join-Path $publish "paket"
if (Test-Path $packen) { Remove-Item $packen -Recurse -Force }
New-Item -ItemType Directory -Path $packen | Out-Null
Copy-Item (Join-Path $publish "LabSuite.exe") $packen
Copy-Item (Join-Path $publish "LIESMICH.txt") $packen
Copy-Item (Join-Path $publish "LICENSE") $packen
Copy-Item (Join-Path $publish "THIRD-PARTY-NOTICES.txt") $packen
Compress-Archive -Path (Join-Path $packen "*") -DestinationPath $zip
$nsiQuelle = Join-Path $root "installer\LabSuite.nsi"
$nsi = Join-Path $publish "LabSuite.nsi"
[IO.File]::WriteAllText($nsi, [IO.File]::ReadAllText($nsiQuelle), $utf8bom)
# Optik des Installers (suite-look.nsh) und Seitenbilder liegen neben dem Skript und müssen neben der .nsi liegen.
Copy-Item (Join-Path $root "installer\suite-look.nsh") (Join-Path $publish "suite-look.nsh") -Force
Copy-Item (Join-Path $root "installer\bilder") (Join-Path $publish "bilder") -Recurse -Force
$makensis = "D:\Coding\SharpLab\tools\nsis\makensis.exe"
if (-not (Test-Path $makensis)) { $makensis = "makensis" }
# PowerShell 5.1 und 7 übergeben Argumente an native Programme unterschiedlich.
# Die Prozess-API hält einen Pfad mit Leerzeichen als einen Parameter, ohne Anführungszeichen in den NSIS-Define zu schreiben.
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $makensis
$psi.Arguments = "/DVERSION=$version `"/DSRC=$publish`" `"/DOUT=$setup`" `"$nsi`""
$psi.UseShellExecute = $false
$nsis = [Diagnostics.Process]::Start($psi)
$nsis.WaitForExit()
if ($nsis.ExitCode -ne 0) { throw "makensis fehlgeschlagen" }
Get-ChildItem $release -File | Where-Object { $_.Extension -eq ".sha256" } | Remove-Item -Force
foreach ($datei in @($zip, $setup)) {
    $hash = (Get-FileHash $datei -Algorithm SHA256).Hash.ToLower()
    $name = Split-Path $datei -Leaf
    [IO.File]::WriteAllText("$datei.sha256", "$hash  $name`n")
}
Write-Output "Version $version"
Get-ChildItem $release | Select-Object Name, Length | Format-Table -AutoSize
& (Join-Path $PSScriptRoot "powershelllab-bauen.ps1") -Version $version
