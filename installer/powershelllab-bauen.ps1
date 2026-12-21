param([Parameter(Mandatory=$true)][string]$Version)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publish = Join-Path $root "publish\powershelllab"
$release = Join-Path $root "release"
$proj = Join-Path $root "src\PowerShellLab\PowerShellLab.csproj"
if ((Get-Content $proj -Raw) -notmatch "<Version>$([regex]::Escape($Version))</Version>") { throw "PowerShellLab-Version stimmt nicht mit DEV Suite überein" }
dotnet publish $proj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $publish
if ($LASTEXITCODE -ne 0) { throw "PowerShellLab publish fehlgeschlagen" }
Copy-Item (Join-Path $root "src\LabSuite\Ressourcen\powershelllab.ico") $publish
Copy-Item (Join-Path $root "src\PowerShellLab\PowerShellLab-LIESMICH.txt") $publish
Copy-Item (Join-Path $root "LICENSE") $publish
Copy-Item (Join-Path $root "src\PowerShellLab\LICENSE-AvalonEdit.txt") $publish
$setup = Join-Path $release "PowerShellLab-Setup.exe"
$zip = Join-Path $release "PowerShellLab-Windows.zip"
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = "makensis"
$nsi = Join-Path $publish "PowerShellLab.nsi"
[IO.File]::WriteAllText($nsi, [IO.File]::ReadAllText((Join-Path $PSScriptRoot "PowerShellLab.nsi")), [Text.UTF8Encoding]::new($true))
$psi.Arguments = "/DVERSION=$Version `"/DSRC=$publish`" `"/DOUT=$setup`" `"$nsi`""
$psi.UseShellExecute = $false
$p = [Diagnostics.Process]::Start($psi)
$p.WaitForExit()
if ($p.ExitCode -ne 0) { throw "PowerShellLab makensis fehlgeschlagen" }
Compress-Archive -Path (Join-Path $publish "PowerShellLab.exe"), (Join-Path $publish "PowerShellLab-LIESMICH.txt"), (Join-Path $publish "LICENSE"), (Join-Path $publish "LICENSE-AvalonEdit.txt") -DestinationPath $zip -Force
foreach ($file in @($setup, $zip)) {
    $hash = (Get-FileHash $file -Algorithm SHA256).Hash.ToLower()
    [IO.File]::WriteAllText("$file.sha256", "$hash  $(Split-Path $file -Leaf)`n")
}

