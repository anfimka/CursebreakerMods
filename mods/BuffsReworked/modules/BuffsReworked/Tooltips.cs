using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Ability = AbilityHandler.Ability;
using Buff = UnitBuffs.Buff;

namespace BuffsReworked
{
    internal static class Tooltips
    {
        private static bool hasRow;
        private static Func<Player, Ability, float, float> previous;

        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(UI_Buffs), "GetRemainingTimeText"),
                postfix: new HarmonyMethod(typeof(Tooltips), "Remaining"));
            foreach (string module in new[] { "BetterAbilityTooltips", "BetterTraitTooltips" })
            {
                var type = Type.GetType(module + ".Duration, " + module, false);
                if (type == null) continue;
                var property = type.GetProperty("Resolver", BindingFlags.Static | BindingFlags.Public);
                if (property == null) continue;
                harmony.Patch(AccessTools.Method(type, "Format"),
                    prefix: new HarmonyMethod(typeof(Tooltips), "Format"));
                if (module == "BetterAbilityTooltips")
                {
                    previous = (Func<Player, Ability, float, float>)property.GetValue(null, null);
                    hasRow = true;
                }
                else if (hasRow) continue; // Trait tooltips already forward to the ability resolver.
                property.SetValue(null, new Func<Player, Ability, float, float>(Resolve), null);
            }

            var target = AccessTools.DeclaredMethod(typeof(UI_AbilityTooltips), "ItemTooltip",
                new[] { typeof(int), typeof(LUI.LUI_Image) });
            var patch = new HarmonyMethod(typeof(Tooltips), "Descriptions");
            patch.after = new[] { "cursebreaker.betterabilitytooltips" };
            harmony.Patch(target, transpiler: patch);
        }

        internal static float Resolve(Player player, Ability spell, float original)
        {
            if (ReferenceEquals(player, null) || !Plugin.Effects.ContainsKey(spell.abilityId))
                return previous == null ? original : previous(player, spell, original);
            int seconds = Plugin.Lifetime(player, spell.abilityId);
            // BetterUI hides zero and rejects Infinity. This token is UI-only.
            return seconds == 0 ? float.MaxValue : seconds;
        }

        internal static bool Format(float __0, ref string __result)
        {
            if (__0 != float.MaxValue) return true;
            __result = "∞";
            return false;
        }

        internal static void Remaining(Buff __0, ref string __result)
        {
            if (__0 != null && __0.endTimer == 0 && __0.totalTime == 1 && Plugin.Effects.ContainsValue(__0.typeId))
                __result = Loc.Get("Remaining", "Remaining: ∞");
        }

        // Both normal and Shift paths read the description. Keep the original data
        // untouched and accept either vanilla field reads or BetterUI's accessor.
        internal static IEnumerable<CodeInstruction> Descriptions(IEnumerable<CodeInstruction> instructions)
        {
            var field = typeof(Ability).GetField("description");
            foreach (var instruction in instructions)
            {
                yield return instruction;
                var method = instruction.operand as MethodInfo;
                if (instruction.LoadsField(field) || (instruction.opcode == OpCodes.Call && method != null &&
                    method.Name == "For" && method.DeclaringType.FullName == "BetterAbilityTooltips.Descriptions"))
                {
                    yield return new CodeInstruction(OpCodes.Ldloc_0);
                    yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Tooltips), "Describe"));
                }
            }
        }

        internal static string Describe(string original, Ability spell)
        {
            string text;
            switch (spell.abilityId)
            {
                case 10: text = Loc.Get("IncreasesSpellResistance", "Increases spell resistance."); break;
                case 68: text = Loc.Get("IncreasesMeleeAndRangedProtection", "Increases melee and ranged protection."); break;
                case 150: text = Loc.Get("IncreasesMeleeDamage", "Increases melee damage."); break;
                case 151: text = Loc.Get("IncreasesRangedDamage", "Increases ranged damage."); break;
                case 152: text = Loc.Get("IncreasesManaRestoration", "Increases mana restoration."); break;
                case 102: text = Loc.Get("APrayerChantThatHelpsAgainst", "A prayer chant that helps against restless spirits.\n\nIncreases damage against undead."); break;
                case 92: text = Loc.Get("BarnsySLiquorSetsTargetsOn", "Barnsy's liquor sets targets on fire when arrows hit. Burning damage and buff duration use the higher of Archery or Alchemy."); break;
                case 341: text = Loc.Get("ArrowsAndCrossbowBoltsDealExtra", "Arrows and crossbow bolts deal extra area magic damage and slow enemies. Buff duration uses the higher of Archery or Sorcery."); break;
                default: return original;
            }
            if (!hasRow && !ReferenceEquals(Player.instance, null))
            {
                int seconds = Plugin.Lifetime(Player.instance, spell.abilityId);
                text += "\n" + Loc.Get("Duration", "Effect duration") + " " + (seconds == 0 ? "∞" : seconds + Loc.Get("SecondsSuffix", " s"));
            }
            string rule = spell.abilityId == 92 || spell.abilityId == 341
                ? Loc.Get("EachLevelAboveTheFirstIncreases", "Each level above the first increases duration by 3.5%. From level 100, the effect lasts until death or logout.")
                : Loc.Get("SorceryDurationRule", "Each Sorcery level above the first increases duration by 3.5%. From level 100, the effect lasts until death or logout.");
            return "<color=green>" + text + "</color>\n\n" + rule;
        }
    }
}
