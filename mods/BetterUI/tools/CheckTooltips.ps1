param($managed, $core, $dll)
$ErrorActionPreference = 'Stop'
Add-Type -Path "$core\Mono.Cecil.dll"
$game = [Mono.Cecil.AssemblyDefinition]::ReadAssembly("$managed\Assembly-CSharp.dll")
try {
    # Load types for signatures only. Do not initialize the plugin or run game methods.
    foreach ($path in "$managed\UnityEngine.CoreModule.dll","$managed\UnityEngine.dll","$core\0Harmony.dll","$core\BepInEx.dll","$managed\Assembly-CSharp.dll",$dll) {
        $assembly = [Reflection.Assembly]::LoadFrom($path)
    }
    $plugin = $assembly.GetType('WiderTooltips.Plugin',$true)
    $resize = $plugin.GetMethod('Resize',[Reflection.BindingFlags]'NonPublic,Static')
    $field = $plugin.GetField('extra',[Reflection.BindingFlags]'NonPublic,Static')
    foreach ($pct in 101..150) {
        $delta = [int][Math]::Floor((250 * ($pct - 100) + 50) / 100)
        $field.SetValue($null,$delta)
        foreach ($kind in 'Item','Ability','Trait') {
            $type = $game.MainModule.GetType("UI_${kind}Tooltips")
            $runtime = [Type]::GetType("$($type.Name), Assembly-CSharp",$true)
            $create = if ($kind -eq 'Trait') { 'Tooltip' } else { 'ItemTooltip' }
            $position = if ($kind -eq 'Item') { 'PositionInventoryTooltip' } else { 'PositionTooltip' }
            foreach ($name in $create,$position) {
                $methods = @($type.Methods | Where-Object { $_.Name -eq $name -and ($name -eq $position -or $_.Parameters.Count -ge 2) })
                if ($methods.Count -ne 1) { throw "Ambiguous $kind $name" }
                $original = $runtime.Module.ResolveMethod($methods[0].MetadataToken.ToInt32())
                $code = [System.Collections.Generic.List[HarmonyLib.CodeInstruction]]::new()
                # Project the instruction types consumed by Resize from the installed game.
                foreach ($i in $methods[0].Body.Instructions) {
                    if ($i.OpCode.Name -eq 'ldc.i4') { $code.Add([HarmonyLib.CodeInstruction]::new([Reflection.Emit.OpCodes]::Ldc_I4,$i.Operand)) }
                    if ($i.OpCode.Name -eq 'ldc.r4') { $code.Add([HarmonyLib.CodeInstruction]::new([Reflection.Emit.OpCodes]::Ldc_R4,$i.Operand)) }
                    if ($i.OpCode.Name -eq 'callvirt' -and $i.Operand.Name -eq 'GetPreferredHeight') {
                        $code.Add([HarmonyLib.CodeInstruction]::new([Reflection.Emit.OpCodes]::Callvirt,$runtime.Module.ResolveMethod($i.Operand.MetadataToken.ToInt32())))
                    }
                }
                $result = $resize.Invoke($null,@($code,$original))
                $expected = if ($name -eq $create) { 250+$delta } elseif ($kind -eq 'Item') { -610-$delta } else { -510-$delta }
                if ($result.operand -notcontains $expected) { throw "Missing $expected in $kind $name" }
                if ($name -eq 'Tooltip' -and ($result.operand.Name -notcontains 'FitTrait')) { throw 'Trait height patch missing' }
            }
        }
    }
    Write-Output "Checked 6 tooltip methods at 101-150%"
} finally { $game.Dispose() }



