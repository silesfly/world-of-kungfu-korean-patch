# Builds the payload folder that hyup-pack reads as its -deploy directory:
# patch.json plus only the files installed into the game folder.
#
#   powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass `
#       -File tools\prepare-payload.ps1 `
#       -PluginDll <built WorldOfKungfuKoreanPatch.dll> `
#       -FontsDir <folder with NotoSansKR-Medium.ttf, SongMyung-Regular.ttf, OFL.txt> `
#       [-BepInExZip <BepInEx_win_x64_5.4.23.6.zip>] [-OutDir payload]
#
# The official BepInEx win_x64 release is used as-is except that the shared
# BepInEx/config/BepInEx.cfg file is never copied. Licences, README, changelog,
# install.cmd and uninstall.cmd are not part of the payload.
# ZIP notice: https://github.com/BepInEx/BepInEx/blob/v5.4.23.6/LICENSE
param(
    [Parameter(Mandatory = $true)][string]$PluginDll,
    [Parameter(Mandatory = $true)][string]$FontsDir,
    [string]$OutDir = "payload",
    [string]$BepInExZip = "",
    [string]$BepInExVersion = "5.4.23.6",
    [string]$BepInExSha256 = "6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755"
)

$ErrorActionPreference = "Stop"

function Get-Sha256Hex([string]$path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $stream = [System.IO.File]::OpenRead($path)
        try {
            return ([System.BitConverter]::ToString($sha.ComputeHash($stream))).Replace("-", "").ToLowerInvariant()
        }
        finally { $stream.Dispose() }
    }
    finally { $sha.Dispose() }
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$pluginDll = (Resolve-Path -LiteralPath $PluginDll).Path
$fontsDir = (Resolve-Path -LiteralPath $FontsDir).Path
$outPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutDir)
if (Test-Path -LiteralPath $outPath) {
    if (@(Get-ChildItem -LiteralPath $outPath -Force).Count -gt 0) {
        throw "output folder is not empty: $outPath"
    }
}
$patchJson = Join-Path $repoRoot "patch.json"
$tsv = Join-Path $repoRoot "BepInEx\plugins\WorldOfKungfuKoreanPatch\data\translations.tsv"
foreach ($required in @($patchJson, $tsv)) {
    if (!(Test-Path -LiteralPath $required -PathType Leaf)) { throw "missing required file: $required" }
}
foreach ($font in @("NotoSansKR-Medium.ttf", "SongMyung-Regular.ttf", "OFL.txt")) {
    if (!(Test-Path -LiteralPath (Join-Path $fontsDir $font) -PathType Leaf)) {
        throw "missing font file: $(Join-Path $fontsDir $font)"
    }
}

$tempRoot = Join-Path $env:TEMP ("wok-payload-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tempRoot | Out-Null
try {
    $zipPath = $BepInExZip
    if (!$zipPath) {
        $zipPath = Join-Path $tempRoot ("BepInEx_win_x64_" + $BepInExVersion + ".zip")
        $url = "https://github.com/BepInEx/BepInEx/releases/download/v$BepInExVersion/BepInEx_win_x64_$BepInExVersion.zip"
        Write-Host "downloading $url"
        Invoke-WebRequest -Uri $url -OutFile $zipPath -UseBasicParsing
    }
    $zipPath = (Resolve-Path -LiteralPath $zipPath).Path
    $actualHash = Get-Sha256Hex $zipPath
    if ($actualHash -ne $BepInExSha256.ToLowerInvariant()) {
        throw "unexpected BepInEx release archive SHA-256: $actualHash"
    }

    $extractDir = Join-Path $tempRoot "bepinex"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::ExtractToDirectory($zipPath, $extractDir)
    foreach ($required in @(".doorstop_version", "doorstop_config.ini", "winhttp.dll", "BepInEx\core\BepInEx.dll")) {
        if (!(Test-Path -LiteralPath (Join-Path $extractDir $required) -PathType Leaf)) {
            throw "BepInEx release is missing $required"
        }
    }

    if (!(Test-Path -LiteralPath $outPath)) {
        New-Item -ItemType Directory -Path $outPath | Out-Null
    }

    $notice = Join-Path $PSScriptRoot "BepInEx-LICENSE.txt"
    if (!(Select-String -LiteralPath $notice -SimpleMatch "Copyright (c) 2018 Bepis" -Quiet)) {
        throw "missing BepInEx MIT notice"
    }
    Copy-Item -LiteralPath $notice -Destination ($outPath.TrimEnd("\", "/") + ".BepInEx-LICENSE.txt")

    # Loader files and core libraries, never BepInEx/config/BepInEx.cfg.
    foreach ($name in @(".doorstop_version", "doorstop_config.ini", "winhttp.dll")) {
        Copy-Item -LiteralPath (Join-Path $extractDir $name) -Destination (Join-Path $outPath $name)
    }
    $coreSrc = Join-Path $extractDir "BepInEx\core"
    $coreDst = Join-Path $outPath "BepInEx\core"
    New-Item -ItemType Directory -Path $coreDst -Force | Out-Null
    Get-ChildItem -LiteralPath $coreSrc -File -Recurse | ForEach-Object {
        $rel = $_.FullName.Substring($coreSrc.Length).TrimStart("\")
        $dst = Join-Path $coreDst $rel
        New-Item -ItemType Directory -Path (Split-Path -Parent $dst) -Force | Out-Null
        Copy-Item -LiteralPath $_.FullName -Destination $dst
    }

    $pluginDir = Join-Path $outPath "BepInEx\plugins\WorldOfKungfuKoreanPatch"
    New-Item -ItemType Directory -Path (Join-Path $pluginDir "data") -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $pluginDir "fonts") -Force | Out-Null
    Copy-Item -LiteralPath $pluginDll -Destination (Join-Path $pluginDir "WorldOfKungfuKoreanPatch.dll")
    Copy-Item -LiteralPath $tsv -Destination (Join-Path $pluginDir "data\translations.tsv")
    foreach ($font in @("NotoSansKR-Medium.ttf", "SongMyung-Regular.ttf", "OFL.txt")) {
        Copy-Item -LiteralPath (Join-Path $fontsDir $font) -Destination (Join-Path $pluginDir "fonts\$font")
    }
    Copy-Item -LiteralPath $patchJson -Destination (Join-Path $outPath "patch.json")

    $sharedCfg = Join-Path $outPath "BepInEx\config\BepInEx.cfg"
    if (Test-Path -LiteralPath $sharedCfg) { throw "shared BepInEx.cfg must not be in the payload" }
    $files = Get-ChildItem -LiteralPath $outPath -File -Recurse | Sort-Object FullName
    Write-Host ("payload ready: {0} files -> {1}" -f $files.Count, $outPath)
    foreach ($f in $files) {
        Write-Host ("  {0}" -f $f.FullName.Substring($outPath.Length).TrimStart("\"))
    }
}
finally {
    Remove-Item -LiteralPath $tempRoot -Recurse -Force -ErrorAction SilentlyContinue
}
