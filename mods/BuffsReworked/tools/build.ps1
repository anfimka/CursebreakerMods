#requires -Version 7.0
param([string]$Game = 'C:\Programs\Steam\steamapps\common\Cursebreaker')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$managed = Join-Path $Game 'Cursebreaker_Data\Managed'
$core = Join-Path $Game 'BepInEx\core'
$out = Join-Path $root 'dist\BuffsReworked'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$refs = foreach ($name in 'mscorlib','System','System.Core','System.Xml','netstandard','UnityEngine','UnityEngine.CoreModule','UnityEngine.InputLegacyModule','UnityEngine.UI','UnityEngine.TextRenderingModule','UnityEngine.UIModule','Assembly-CSharp') {
    "/reference:$managed\$name.dll"
}
$refs += "/reference:$core\0Harmony.dll", "/reference:$core\BepInEx.dll"
$stage = (New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ([guid]::NewGuid().ToString()))).FullName
$ui = Join-Path $root '..\BetterUI\dist\BetterUI'
if (!(Test-Path "$ui\BetterAbilityTooltips.dll")) { $ui = Join-Path $Game 'BepInEx\plugins\BetterUI' }
try {
    $sources = (Get-ChildItem "$root\modules\BuffsReworked\*.cs").FullName
    & $csc /nologo /target:library /optimize+ /nostdlib /noconfig /codepage:65001 @refs "/out:$stage\BuffsReworked.dll" @sources "$root\modules\ModLocalization\Loc.cs"
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    & $csc /nologo /target:exe /optimize+ /nostdlib /noconfig /codepage:65001 @refs "/reference:$stage\BuffsReworked.dll" "/out:$stage\Check.exe" "$PSScriptRoot\Check.cs" "$PSScriptRoot\CheckText.cs"
    if ($LASTEXITCODE) { throw 'Test compilation failed' }
    & "$stage\Check.exe" $managed $core $stage $ui
    if ($LASTEXITCODE) { throw 'Layout check failed' }
    & "$PSHOME\pwsh.exe" -NoProfile -File "$PSScriptRoot\Values.ps1" $managed $core $stage $ui
    if ($LASTEXITCODE) { throw 'Gameplay check failed' }
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    Copy-Item -LiteralPath "$stage\BuffsReworked.dll" -Destination $out -Force
    Write-Output "Verified BuffsReworked: $out"
} finally {
    foreach ($file in 'Check.exe','BuffsReworked.dll') {
        if (Test-Path -LiteralPath "$stage\$file") { Remove-Item -LiteralPath "$stage\$file" }
    }
    [IO.Directory]::Delete($stage)
}
