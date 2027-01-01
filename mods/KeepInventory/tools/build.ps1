#requires -Version 7.0
param([string]$Game = 'C:\Programs\Steam\steamapps\common\Cursebreaker')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$managed = Join-Path $Game 'Cursebreaker_Data\Managed'
$core = Join-Path $Game 'BepInEx\core'
$out = Join-Path $root 'dist\KeepInventory'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$refs = foreach ($name in 'mscorlib','System','System.Core','System.Xml','netstandard','UnityEngine','UnityEngine.CoreModule','Assembly-CSharp') {
    "/reference:$managed\$name.dll"
}
$refs += "/reference:$core\0Harmony.dll", "/reference:$core\BepInEx.dll"
$stage = (New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ([guid]::NewGuid().ToString()))).FullName
try {
    [string[]]$sources = (Get-ChildItem "$root\modules\KeepInventory\*.cs").FullName
    & $csc /nologo /target:library /optimize+ /nostdlib /noconfig /codepage:65001 @refs "/out:$stage\KeepInventory.dll" @sources "$root\modules\ModLocalization\Loc.cs"
    if ($LASTEXITCODE) { throw 'Compilation failed' }
    & $csc /nologo /target:exe /optimize+ /nostdlib /noconfig /codepage:65001 @refs "/reference:$stage\KeepInventory.dll" "/out:$stage\Check.exe" "$PSScriptRoot\Check.cs" "$PSScriptRoot\CheckText.cs" "/reference:$core\Mono.Cecil.dll"
    if ($LASTEXITCODE) { throw 'Test compilation failed' }
    & "$stage\Check.exe" $managed $core $stage
    if ($LASTEXITCODE) { throw 'KeepInventory check failed' }
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    Copy-Item -LiteralPath "$stage\KeepInventory.dll" -Destination $out -Force
    Write-Output "Verified KeepInventory: $out"
} finally {
    foreach ($file in 'Check.exe','KeepInventory.dll') {
        if (Test-Path -LiteralPath "$stage\$file") { Remove-Item -LiteralPath "$stage\$file" }
    }
    [IO.Directory]::Delete($stage)
}

