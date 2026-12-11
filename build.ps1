# Builds dist\TLCVR-Setup.exe from src. Needs the .NET Framework 4 csc that ships with Windows.
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319\csc.exe"
}
if (-not (Test-Path $csc)) { throw "csc.exe not found. Install the .NET Framework 4.x." }

$dist = Join-Path $root "dist"
if (-not (Test-Path $dist)) { New-Item -ItemType Directory -Path $dist | Out-Null }

$sources = Get-ChildItem (Join-Path $root "src\*.cs") | ForEach-Object { $_.FullName }
if (-not $sources) { throw "No .cs sources found in src." }

& $csc /nologo /target:winexe /optimize+ /codepage:65001 `
    "/out:$(Join-Path $dist 'TLCVR-Setup.exe')" `
    "/win32manifest:$(Join-Path $root 'src\app.manifest')" `
    "/resource:$(Join-Path $root 'profile\config.txt'),config.txt" `
    "/resource:$(Join-Path $root 'profile\user_script.txt'),user_script.txt" `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
    /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll `
    $sources

if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }
Write-Host "Built: $dist\TLCVR-Setup.exe"
