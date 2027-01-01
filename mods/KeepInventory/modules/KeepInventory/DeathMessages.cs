using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace KeepInventory
{
    [HarmonyPatch]
    internal static class DeathMessages
    {
        internal static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(UI_DeathInfo), "Activate");
            yield return AccessTools.Method(typeof(UI_TutorialTips), "Start");
        }

        // Change only literals in the death window and its tutorial, before LUI renders them.
        internal static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            int dimensions = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldstr)
                {
                    string text = (string)instruction.operand;
                    if (text.StartsWith("You’ve risen again at the nearest cemetery", StringComparison.Ordinal))
                        instruction.operand = Loc.Get("Inventory", "You’ve come back to life. Your items stay in your inventory.");
                    else if (text.StartsWith("It is also possible to find your lost items", StringComparison.Ordinal))
                        instruction.operand = Loc.Get("Equipment", "Your gear stays equipped. You’re ready to continue your journey.");
                    else if (text.StartsWith("You have died and resurrected at the nearest resurrection point.", StringComparison.Ordinal))
                        instruction.operand = Loc.Get("Tutorial", "When you die, your items stay in your inventory and your gear stays equipped. Quests can still remove items.");
                    else if (text == "DeathLocation")
                        instruction.operand = "BottomRightTabs/Inventory";
                    else if (text == "DeathInfo/Scavenger")
                    {
                        instruction.operand = "BottomRightTabs/Equipment";
                        dimensions = 2;
                    }
                }
                // Match the inventory icon size instead of stretching the tab icon to 100x100.
                else if (dimensions > 0 && instruction.opcode == OpCodes.Ldc_R4 && (float)instruction.operand == 100f)
                {
                    instruction.operand = 50f;
                    dimensions--;
                }
                else if (instruction.opcode == OpCodes.Callvirt)
                    dimensions = 0;
                yield return instruction;
            }
        }
    }
}
