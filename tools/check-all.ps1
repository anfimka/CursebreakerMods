#requires -Version 7.0
param([string]$Game = 'C:\Programs\Steam\steamapps\common\Cursebreaker', [string]$Python = 'python')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
& "$root\localization\tools\build.ps1" -Game $Game
& $Python -X utf8 "$root\localization\tools\verify-mods.py"
if ($LASTEXITCODE) { throw 'Template validation failed' }
$previous = $env:CURSEBREAKER_TEST_LOCALE
try {
    $env:CURSEBREAKER_TEST_LOCALE = $null
    foreach ($name in 'BetterUI','BuffsReworked','GatheringSpeed','KeepInventory') {
        & "$root\mods\$name\tools\build.ps1" -Game $Game
    }
} finally { $env:CURSEBREAKER_TEST_LOCALE = $previous }
& "$PSHOME\pwsh.exe" -NoProfile -File "$root\localization\tools\check-fallback.ps1" -Root $root
if ($LASTEXITCODE) { throw 'Localization fallback failed' }
& $Python -X utf8 "$PSScriptRoot\release.py"
if ($LASTEXITCODE) { throw 'Package verification failed' }
