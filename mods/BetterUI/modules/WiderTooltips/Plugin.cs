using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using LUI;

namespace WiderTooltips
{
    [BepInDependency("cursebreaker.modlocalization", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Id, "WiderTooltips", "1.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "cursebreaker.widertooltips";
        private static int extra;

        private void Awake()
        {
            int percent = Config.Bind("Layout", "WidthPercent", 120,
                new ConfigDescription(Loc.Get("TooltipWidthHelp", "Tooltip width in percent. Restart the game after changing."),
                    new AcceptableValueRange<int>(100, 150))).Value;
            extra = (250 * (percent - 100) + 50) / 100;
            if (extra == 0) return;
            var harmony = new Harmony(Id);
            try
            {
                var patch = new HarmonyMethod(typeof(Plugin), "Resize");
                foreach (var type in new[] { typeof(UI_ItemTooltips), typeof(UI_AbilityTooltips), typeof(UI_TraitTooltips) })
                {
                    bool item = type == typeof(UI_ItemTooltips);
                    var args = item ? new[] { typeof(int), typeof(LUI_Image), typeof(UI_Inventory.InventorySlot) }
                                    : new[] { typeof(int), typeof(LUI_Image) };
                    var create = AccessTools.DeclaredMethod(type, type == typeof(UI_TraitTooltips) ? "Tooltip" : "ItemTooltip", args);
                    var position = AccessTools.DeclaredMethod(type, item ? "PositionInventoryTooltip" : "PositionTooltip");
                    if (create == null || position == null) throw new MissingMethodException(type.Name);
                    harmony.Patch(create, transpiler: patch);
                    harmony.Patch(position, transpiler: patch);
                }
                Logger.LogInfo("Tooltip width = " + (250 + extra) + " (items, abilities, traits)");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex);
                harmony.UnpatchSelf();
            }
        }

        // Preserve labels and exception boundaries by editing operands in place.
        private static IEnumerable<CodeInstruction> Resize(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var code = new List<CodeInstruction>(instructions);
            bool item = original.DeclaringType == typeof(UI_ItemTooltips);
            if (original.Name.StartsWith("Position", StringComparison.Ordinal))
            {
                // Fixed offsets are relative to the right edge. Comparison spacing already uses GetSize().
                Shift(code, item ? -610f : -510f, 1);
                return code;
            }
            Shift(code, 250, 1);
            if (original.DeclaringType == typeof(UI_AbilityTooltips))
            {
                // Descending order: at 120% a widened label becomes 200 too.
                Shift(code, 200f, 1); // ingredients
                Shift(code, 150f, 3); // labels
                Shift(code, 120f, 3); // value positions
            }
            if (original.DeclaringType == typeof(UI_TraitTooltips))
            {
                Shift(code, 240f, 1);
                Shift(code, 230f, 2);
                var measure = typeof(LUI_Text).GetMethod("GetPreferredHeight", Type.EmptyTypes);
                var calls = code.FindAll(c => c.opcode == OpCodes.Callvirt && Equals(c.operand, measure));
                if (calls.Count != 1) throw new InvalidOperationException("Unexpected trait measurement");
                calls[0].opcode = OpCodes.Call;
                calls[0].operand = typeof(Plugin).GetMethod("FitTrait");
            }
            return code;
        }

        private static void Shift(List<CodeInstruction> code, object value, int expected)
        {
            var op = value is int ? OpCodes.Ldc_I4 : OpCodes.Ldc_R4;
            var matches = code.FindAll(c => c.opcode == op && Equals(c.operand, value));
            if (matches.Count != expected) throw new InvalidOperationException("Unexpected layout constant " + value);
            foreach (var c in matches)
            {
                if (value is int) c.operand = (int)value + extra;
                else c.operand = (float)value + Math.Sign((float)value) * extra;
            }
        }

        public static float FitTrait(LUI_Text text)
        {
            float height = text.GetPreferredHeight();
            text.SetSize(text.GetSize().x, height);
            return height;
        }
    }
}

