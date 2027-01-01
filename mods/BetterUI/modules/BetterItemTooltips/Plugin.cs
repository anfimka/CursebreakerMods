using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using HarmonyLib;
using Item = ItemHandler.Item;
using Stat = StatsHandler.Stat;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Check")]

namespace BetterItemTooltips
{
    [BepInDependency("cursebreaker.modlocalization", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Id, "BetterItemTooltips", "1.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "cursebreaker.betteritemtooltips";

        internal static MethodInfo Target()
        {
            return AccessTools.DeclaredMethod(typeof(UI_ItemTooltips), "ItemTooltip",
                new[] { typeof(int), typeof(LUI.LUI_Image), typeof(UI_Inventory.InventorySlot) });
        }

        private void Awake()
        {
            var harmony = new Harmony(Id);
            try
            {
                harmony.Patch(Target(), transpiler: new HarmonyMethod(typeof(Plugin), "FormatStats"));
                Logger.LogInfo("Better Item Tooltips enabled");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex);
                harmony.UnpatchSelf();
            }
        }

        private static readonly MethodInfo Original = AccessTools.DeclaredMethod(typeof(Stat), "GetValueString");
        private static readonly Func<Stat, string> OriginalValue =
            (Func<Stat, string>)Delegate.CreateDelegate(typeof(Func<Stat, string>), Original);

        // Native code supplies the positive sign, label, colour and icon.
        internal static string ItemValue(Stat stat, Item item)
        {
            if (stat.type == StatsHandler.StatType.manaregen)
                return Details.Number(stat.value / 5f);
            if (item.IsEquippable()) return Details.Number(stat.value);
            return stat.value < 0 ? stat.value.ToString() : OriginalValue(stat);
        }

        internal static IEnumerable<CodeInstruction> FormatStats(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var value = typeof(Stat).GetField("value");
            var number = typeof(float).GetMethod("ToString", Type.EmptyTypes);
            var format = AccessTools.DeclaredMethod(typeof(Plugin), "ItemValue");
            var stats = typeof(Item).GetField("stats");
            int source = code.FindLastIndex(c => c.opcode == OpCodes.Ldfld && Equals(c.operand, stats));
            if (source < 1 || !code[source-1].IsLdloc())
                throw new InvalidOperationException("Missing item for comparison card");
            var item = code[source-1];
            if (!code[source+1].Calls(typeof(List<Stat>).GetMethod("GetEnumerator")))
                throw new InvalidOperationException("Unexpected item stat loop");
            code[source].opcode = OpCodes.Call;
            code[source].operand = AccessTools.DeclaredMethod(typeof(Details), "Rows");
            int bonuses = 0, penalties = 0, hammers = 0;
            for (int i = source; i < code.Count; i++)
            {
                if (code[i].Calls(Original))
                {
                    code.Insert(i++, new CodeInstruction(item.opcode, item.operand));
                    bonuses++;
                }
                else if (code[i-1].opcode == OpCodes.Ldflda && Equals(code[i-1].operand, value)
                         && code[i].Calls(number))
                {
                    code[i-1].opcode = item.opcode;
                    code[i-1].operand = item.operand;
                    penalties++;
                }
                else
                {
                    // Match the category check even when CursebreakerRu translated the literal.
                    if (code[i].opcode == OpCodes.Ldstr && code[i-2].opcode.FlowControl == FlowControl.Cond_Branch
                        && code[i-3].Calls(typeof(List<ItemHandler.ItemCategory>).GetMethod("Contains"))
                        && code[i-4].LoadsConstant((long)ItemHandler.ItemCategory.blacksmithhammer))
                    {
                        code[i].operand = Loc.Get("AnvilBonus", "\n\n<color=green>Smithing XP at the anvil +10% for recipes without fixed XP.</color>");
                        hammers++;
                    }
                    continue;
                }
                code[i].opcode = OpCodes.Call;
                code[i].operand = format;
            }

            // Append to the complete description before LUI measures its preferred height.
            int draw = code.FindLastIndex(c => c.operand is MethodInfo &&
                ((MethodInfo)c.operand).Name == "AddText");
            if (bonuses != 1 || penalties != 1 || hammers != 1 || draw < 5 ||
                !code[draw-5].IsLdloc() || code[draw-4].opcode != OpCodes.Dup ||
                code[draw-1].opcode != OpCodes.Ldstr)
                throw new InvalidOperationException("Unexpected item layout in ItemTooltip");
            code.InsertRange(draw-4, new[] {
                new CodeInstruction(item.opcode, item.operand),
                new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(Details), "Append"))
            });
            return code;
        }
    }
}
