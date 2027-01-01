#requires -Version 7.0
param([string]$Game = 'C:\Programs\Steam\steamapps\common\Cursebreaker')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$managed = Join-Path $Game 'Cursebreaker_Data\Managed'
$core = Join-Path $Game 'BepInEx\core'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$refs = foreach ($name in 'mscorlib','System','System.Core','System.Xml','netstandard','UnityEngine','UnityEngine.CoreModule','System.Runtime.Serialization') {
    "/reference:$managed\$name.dll"
}
New-Item -ItemType Directory -Force -Path "$root\dist\ModLocalization" | Out-Null
& $csc /nologo /target:library /optimize+ /nostdlib /noconfig /codepage:65001 @refs "/reference:$core\BepInEx.dll" "/out:$root\dist\ModLocalization\ModLocalization.dll" "$root\modules\ModLocalization\Plugin.cs"
if ($LASTEXITCODE) { throw 'ModLocalization compilation failed' }
Write-Output 'Built ModLocalization'
