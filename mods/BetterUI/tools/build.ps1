#requires -Version 7.0
param([string]$Game = 'C:\Programs\Steam\steamapps\common\Cursebreaker')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$managed = Join-Path $Game 'Cursebreaker_Data\Managed'
$core = Join-Path $Game 'BepInEx\core'
$out = Join-Path $root 'dist\BetterUI'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$refs = foreach ($name in 'mscorlib','System','System.Core','System.Xml','netstandard','UnityEngine','UnityEngine.CoreModule','UnityEngine.InputLegacyModule','UnityEngine.UI','UnityEngine.TextRenderingModule','UnityEngine.UIModule','Assembly-CSharp') {
    "/reference:$managed\$name.dll"
}
$refs += "/reference:$core\0Harmony.dll", "/reference:$core\BepInEx.dll"
$modules = 'BetterCraftingUI','WiderTooltips','BetterInventory','BetterAbilityTooltips','BetterHUD','BetterTraitTooltips','BetterItemTooltips'
$stage = (New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ([guid]::NewGuid().ToString()))).FullName
try {
    foreach ($name in $modules) {
        [string[]]$sources = (Get-ChildItem -LiteralPath "$root\modules\$name" -Filter *.cs -File).FullName
        $defines = @()
        if ($name -eq 'BetterTraitTooltips') {
            $defines = @('/define:TRAIT_PREVIEW')
            $sources += "$root\modules\BetterAbilityTooltips\Effects.cs", "$root\modules\BetterAbilityTooltips\Preview.cs"
        }
        & $csc @defines /nologo /target:library /optimize+ /nostdlib /noconfig /codepage:65001 @refs "/out:$stage\$name.dll" @sources "$root\modules\ModLocalization\Loc.cs"
        if ($LASTEXITCODE) { throw "Compilation failed for $name" }
    }
    $checks = (Get-ChildItem -LiteralPath $PSScriptRoot -Filter 'Check*.cs' -File).FullName
    $plugins = $modules | ForEach-Object { "/reference:$stage\$_.dll" }
    & $csc /nologo /target:exe /nostdlib /optimize+ /noconfig /codepage:65001 @refs @plugins "/out:$stage\Check.exe" @checks
    if ($LASTEXITCODE) { throw 'Test compilation failed' }
    & "$stage\Check.exe" $managed $core $stage
    if ($LASTEXITCODE) { throw 'UI verification failed' }
    # Game XP calculations require MathF, absent from the legacy .NET Framework host.
    & "$PSHOME\pwsh.exe" -NoProfile -File "$PSScriptRoot\CheckTraitValues.ps1" $managed $core $stage
    if ($LASTEXITCODE) { throw 'UI verification failed' }
    # Isolate reflection loads so repeated builds check the new DLL and release file locks.
    & "$PSHOME\pwsh.exe" -NoProfile -File "$PSScriptRoot\CheckTooltips.ps1" $managed $core "$stage\WiderTooltips.dll"
    if ($LASTEXITCODE) { throw 'Tooltip verification failed' }
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    foreach ($name in $modules) {
        Copy-Item -LiteralPath "$stage\$name.dll" -Destination $out -Force
    }
    Write-Output "Verified BetterUI: $out"
} finally {
    foreach ($file in @('Check.exe') + @($modules | ForEach-Object { "$_.dll" })) {
        if (Test-Path -LiteralPath "$stage\$file") { Remove-Item -LiteralPath "$stage\$file" }
    }
    [IO.Directory]::Delete($stage)
}

