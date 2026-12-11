<#
    Installs the UEVR profile for The Last Caretaker (Unreal Engine 5.8).

    Examples:
      powershell -NoProfile -ExecutionPolicy Bypass -File install.ps1
      powershell -NoProfile -ExecutionPolicy Bypass -File install.ps1 -GameDir "D:\Games\Voyage\Voyage\Binaries\Win64"
      powershell -NoProfile -ExecutionPolicy Bypass -File install.ps1 -WhatIf
      powershell -NoProfile -ExecutionPolicy Bypass -File install.ps1 -Zip
      powershell -NoProfile -ExecutionPolicy Bypass -File install.ps1 -Uninstall
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [string]$GameDir = "",
    [switch]$Zip,
    [switch]$Uninstall
)

$ErrorActionPreference = "Stop"

$here       = Split-Path -Parent $MyInvocation.MyCommand.Path
$profileSrc = Join-Path $here "profile"
$savedDir   = Join-Path $here "game-dir.txt"
$appData    = [Environment]::GetFolderPath("ApplicationData")
$uevrRoot   = Join-Path $appData "UnrealVRMod"
$files      = @("config.txt", "user_script.txt")
$fallback   = "VoyageSteam-Win64-Shipping"

if ($GameDir -eq "" -and (Test-Path $savedDir)) {
    $GameDir = (Get-Content $savedDir -TotalCount 1).Trim()
    if ($GameDir -ne "") { Write-Host "Using saved game folder: $GameDir" }
}

function Get-CandidateDirs {
    $dirs = @()
    if ($GameDir -ne "") { $dirs += $GameDir }
    try {
        $steam = (Get-ItemProperty "HKCU:\Software\Valve\Steam" -Name SteamPath -ErrorAction Stop).SteamPath
        if ($steam) { $dirs += (Join-Path $steam "steamapps\common\Voyage\Voyage\Binaries\Win64") }
    } catch { }
    $dirs += "C:\Program Files (x86)\Steam\steamapps\common\Voyage\Voyage\Binaries\Win64"
    $dirs += "C:\Program Files\Steam\steamapps\common\Voyage\Voyage\Binaries\Win64"
    return $dirs | Select-Object -Unique
}

if (-not (Test-Path $profileSrc)) {
    Write-Host "ERROR: profile folder not found next to this script." -ForegroundColor Red
    exit 1
}

$win64 = $null
foreach ($dir in Get-CandidateDirs) {
    if (-not $dir -or -not (Test-Path $dir)) { continue }
    $exe = Get-ChildItem -Path $dir -Filter "Voyage*-Win64-Shipping.exe" -File -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($exe) { $win64 = $dir; break }
}

$names = @()
if ($win64) {
    Get-ChildItem -Path $win64 -Filter "Voyage*-Win64-Shipping.exe" -File |
        ForEach-Object { $names += $_.BaseName }
    if ($PSCmdlet.ShouldProcess($savedDir, "Remember game folder")) {
        Set-Content -Path $savedDir -Value $win64 -Encoding ASCII
    }
} else {
    Write-Host "Game not found. Use -GameDir with the Win64 folder of the game." -ForegroundColor Yellow
    Write-Host "Example: -GameDir 'D:\Games\Voyage\Voyage\Binaries\Win64'" -ForegroundColor Yellow
    $names = @($fallback)
}

if ($Zip -and -not $Uninstall) {
    $name = $names[0]
    $target = Join-Path $here ($name + ".zip")
    $staging = Join-Path ([System.IO.Path]::GetTempPath()) ("tlpvr_" + [guid]::NewGuid().ToString("N"))
    if ($PSCmdlet.ShouldProcess($target, "Build importable profile zip")) {
        New-Item -ItemType Directory -Path (Join-Path $staging $name) -Force | Out-Null
        Copy-Item (Join-Path $profileSrc "*") (Join-Path $staging $name) -Force
        Compress-Archive -Path (Join-Path $staging $name) -DestinationPath $target -Force
        Remove-Item $staging -Recurse -Force
        Write-Host "Zip written: $target" -ForegroundColor Green
        Write-Host "In UEVRInjector.exe press 'Import Config' and pick this zip." -ForegroundColor Green
    }
    exit 0
}

foreach ($name in $names) {
    $dest = Join-Path $uevrRoot $name

    if ($Uninstall) {
        foreach ($file in $files) {
            $path = Join-Path $dest $file
            if (Test-Path $path) {
                if ($PSCmdlet.ShouldProcess($path, "Remove profile file")) { Remove-Item $path -Force }
            }
        }
        $backup = Get-ChildItem -Path $dest -Filter "config.txt.bak-*" -File -ErrorAction SilentlyContinue |
            Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if ($backup) {
            $restore = Join-Path $dest "config.txt"
            if ($PSCmdlet.ShouldProcess($restore, "Restore backed up config")) {
                Copy-Item $backup.FullName $restore -Force
                Write-Host "Restored old config: $($backup.Name)" -ForegroundColor Green
            }
        }
        Write-Host "Profile removed from: $dest" -ForegroundColor Green
        continue
    }

    if (-not (Test-Path $dest)) {
        if ($PSCmdlet.ShouldProcess($dest, "Create profile folder")) {
            New-Item -ItemType Directory -Path $dest -Force | Out-Null
        }
    }

    $config = Join-Path $dest "config.txt"
    $sourceConfig = Join-Path $profileSrc "config.txt"
    $isOurs = $false
    if (Test-Path $config) {
        $isOurs = (Get-FileHash $config).Hash -eq (Get-FileHash $sourceConfig).Hash
    }
    if ((Test-Path $config) -and -not $isOurs) {
        $backup = Join-Path $dest ("config.txt.bak-" + (Get-Date -Format "yyyyMMdd-HHmmss"))
        if ($PSCmdlet.ShouldProcess($backup, "Back up old config")) {
            Copy-Item $config $backup -Force
        }
    }

    foreach ($file in $files) {
        $source = Join-Path $profileSrc $file
        $target = Join-Path $dest $file
        if ($PSCmdlet.ShouldProcess($target, "Install profile file")) {
            Copy-Item $source $target -Force
        }
    }

    if ($WhatIfPreference) {
        Write-Host "Would install profile for: $name" -ForegroundColor Yellow
        Write-Host "  -> $dest"
    } else {
        Write-Host "Profile installed for: $name" -ForegroundColor Green
        Write-Host "  -> $dest"
    }
}

if (-not $Uninstall) {
    Write-Host ""
    Write-Host "Next: start the headset runtime, start UEVRInjector.exe," -ForegroundColor Cyan
    Write-Host "start the game, pick VoyageSteam-Win64-Shipping.exe, choose OpenXR, Inject." -ForegroundColor Cyan
    Write-Host "Press Insert in game to open the UEVR menu." -ForegroundColor Cyan
}
