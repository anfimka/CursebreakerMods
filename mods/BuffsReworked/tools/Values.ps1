param($managed, $core, $stage, $ui)
$ErrorActionPreference = 'Stop'
$check = [Reflection.Assembly]::LoadFrom("$stage\Check.exe")
exit $check.EntryPoint.Invoke($null, (, [string[]]@($managed,$core,$stage,$ui,'values')))
