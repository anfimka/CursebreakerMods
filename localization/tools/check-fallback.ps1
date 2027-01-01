#requires -Version 7.0
param([Parameter(Mandatory)][string]$Root)
$ErrorActionPreference = 'Stop'
# Separate process so the artificial dictionary cannot affect a later build.
$folder = Join-Path $Root 'localization\dist\ModLocalization'
$provider = [Reflection.Assembly]::LoadFrom("$folder\ModLocalization.dll")
$plugin = [Reflection.Assembly]::LoadFrom("$Root\mods\BetterUI\dist\BetterUI\BetterInventory.dll")
$client = $plugin.GetType('Loc',$true)
$lookup = $client.GetMethod('Get',[Reflection.BindingFlags]'Static,NonPublic')
$format = $client.GetMethod('Format',[Reflection.BindingFlags]'Static,NonPublic')
$temp = New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot ([guid]::NewGuid().ToString()))
try {
    Set-Content -LiteralPath "$temp\Common.json" -Value '{"Health":"Здоровье"}' -Encoding utf8NoBOM
    Set-Content -LiteralPath "$temp\BetterUI.json" -Value '{"Empty":" ", "Invalid":"{9}"}' -Encoding utf8NoBOM
    Set-Content -LiteralPath "$temp\Culture.txt" -Value 'de-DE' -Encoding utf8NoBOM
    $install = $provider.GetType('ModLocalization.Catalog').GetMethod('Install')
    $warning = [Action[string]]{param($message) throw $message}
    $install.Invoke($null, @($temp.FullName,$warning))
    $culture = $client.GetField('Culture',[Reflection.BindingFlags]'Static,NonPublic').GetValue($null)
    if ($culture.Name -ne 'de-DE' -or (1.5).ToString('0.0',$culture) -ne '1,5') { throw 'Custom culture' }
    if ($lookup.Invoke($null,@('Health','Health')) -ne 'Здоровье') { throw 'Common lookup' }
    foreach ($key in 'Missing','Empty') {
        if ($lookup.Invoke($null,@($key,'Default')) -ne 'Default') { throw "Fallback for $key" }
    }
    if ($format.Invoke($null,@('Invalid','Value {0}',[object[]]@('42'))) -ne 'Value 42') { throw 'Format fallback' }
    Write-Output 'Shared dictionary, absent, empty and invalid entries verified'
} finally {
    foreach ($name in 'Common.json','BetterUI.json','Culture.txt') {
        if (Test-Path -LiteralPath "$temp\$name") { Remove-Item -LiteralPath "$temp\$name" }
    }
    [IO.Directory]::Delete($temp.FullName)
}
