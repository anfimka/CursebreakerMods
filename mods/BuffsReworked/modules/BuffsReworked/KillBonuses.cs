using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Buff = UnitBuffs.Buff;
using Stat = StatsHandler.StatType;

namespace BuffsReworked
{
    internal sealed class KillBonuses
    {
        internal const int Cap = 10, Duration = 60;
        internal readonly int Trait, Id;
        internal readonly Stat StatType;
        internal readonly string Label, Condition;
        internal static readonly KillBonuses[] All = {
            new KillBonuses(184, 44, Stat.damageMagical, Loc.Get("SpellDamage", "Spell Damage"), Loc.Get("WithMagic", "with magic")),
            new KillBonuses(178, 45, Stat.damagePhysical, Loc.Get("MeleeDamage", "Melee Damage"), Loc.Get("InMelee", "in melee")),
            new KillBonuses(181, 91, Stat.damageRanged, Loc.Get("RangedDamage", "Ranged Damage"), Loc.Get("WithARangedAttack", "with a ranged attack"))
        };

        private KillBonuses(int trait, int id, Stat stat, string label, string condition)
        {
            Trait = trait;
            Id = id;
            StatType = stat;
            Label = label;
            Condition = condition;
        }

        // Failed rolls must still skip healing, mana and movement, but proceed to
        // the original HasTrait check for the damage bonus in the same branch.
        internal static IEnumerable<CodeInstruction> OnKill(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var code = new List<CodeInstruction>(instructions);
            var add = AccessTools.Method(typeof(UnitBuffs), "AddBuff", new[] {typeof(int), typeof(float), typeof(float)});
            var random = AccessTools.Method(typeof(Utils), "Random", Type.EmptyTypes);
            int start = 0;
            foreach (var bonus in All)
            {
                int roll = code.FindIndex(start, x => x.Calls(random));
                int field = code.FindIndex(start, x => x.opcode == OpCodes.Ldsfld &&
                    ((FieldInfo)x.operand).Name == "_" + bonus.Trait);
                int call = field < 0 ? -1 : code.FindIndex(field, x => x.Calls(add));
                if (roll < 0 || field <= roll+2 || call < field+4 ||
                    !code[roll+1].LoadsConstant(75) ||
                    (code[roll+2].opcode != OpCodes.Ble && code[roll+2].opcode != OpCodes.Ble_S) ||
                    code[field-1].opcode != OpCodes.Ldarg_0 ||
                    !code[field+1].Calls(AccessTools.Method(typeof(Traits), "HasTrait", new[] { typeof(int) })) ||
                    !code[call-3].LoadsConstant(bonus.Id) || !Equals(code[call-2].operand,20f) ||
                    !Equals(code[call-1].operand,1f))
                    throw new InvalidOperationException("Unexpected kill reward layout for trait " + bonus.Trait);

                var check = generator.DefineLabel();
                code[field-1].labels.Add(check);
                code[roll+2].operand = check;
                code[call-2].operand = (float)Duration;
                code[call].opcode = OpCodes.Call;
                code[call].operand = AccessTools.Method(typeof(KillBonuses), "Grant");
                start = call+1;
            }
            return code;
        }

        // A single native buff holds the full amount. EndBuff subtracts that exact
        // amount, so recasts only need to add the difference to the current stat.
        internal static Buff Grant(UnitBuffs buffs, int id, float seconds, float amount)
        {
            var current = buffs.GetBuff(id);
            if (current == null && buffs.duringLoop)
            {
                // Tick250 applies queued stats once, after its enumeration finishes.
                foreach (var queued in buffs.buffsToAddAfterLoop)
                    if (queued.typeId == id)
                    {
                        queued.amount = Math.Min(Cap, queued.amount + amount);
                        return queued;
                    }
            }
            if (current == null) return buffs.AddBuff(id, seconds, amount);
            float next = Math.Min(Cap, current.amount + amount);
            if (next > current.amount)
            {
                foreach (var bonus in All)
                    if (bonus.Id == id)
                    {
                        buffs.unit.stats.AddStat(bonus.StatType, next - current.amount);
                        current.amount = next;
                        break;
                    }
            }
            Plugin.SetLifetime(current, Duration);
            return current;
        }

        internal static string Refresh(string condition)
        {
            return Loc.Format("KillRefresh", "Each kill {0} resets the shared timer even at +{1}. When it expires, the entire bonus is lost.", condition, Cap);
        }

        internal static void Descriptions(Traits __instance)
        {
            foreach (var bonus in All)
            {
                Traits.Trait trait;
                if (__instance.traitTemplates.TryGetValue(bonus.Trait, out trait))
                    trait.description = Loc.Format("KillTrait", "{0} +1 per kill {1} for {2} s. Maximum +{3}. ", bonus.Label, bonus.Condition, Duration, Cap) + Refresh(bonus.Condition);
            }
        }

        internal static void Active(Buff __0, ref string __result)
        {
            if (__0 == null) return;
            foreach (var bonus in All)
                if (bonus.Id == __0.typeId)
                {
                    __result = Loc.Format("KillStatus", "{0} +{1} (maximum +{2}).\nEach kill {3} resets the duration to {4} s.", bonus.Label, (int)__0.amount, Cap, bonus.Condition, Duration);
                    return;
                }
        }

        // Reuse BetterTraitTooltips' row builders to retain its icons, order and units.
        private static MethodInfo bonusRow, secondsRow;
        private static FieldInfo description, note;

        internal static void InstallSheet(Harmony harmony)
        {
            var sheet = Type.GetType("BetterTraitTooltips.Sheet, BetterTraitTooltips", false);
            if (sheet == null) return;
            BindSheet(sheet);
            harmony.Patch(AccessTools.Method(sheet,"Read"),
                postfix: new HarmonyMethod(typeof(KillBonuses), "UpdateSheet"));
        }

        internal static void BindSheet(Type sheet)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            bonusRow = sheet.GetMethod("Bonus", flags, null, new[] {typeof(Stat),typeof(float),typeof(string)}, null);
            secondsRow = sheet.GetMethod("Seconds", flags, null, new[] {typeof(string),typeof(float)}, null);
            description = sheet.GetField("Description", flags);
            note = sheet.GetField("Note", flags);
            if (bonusRow == null || secondsRow == null || description == null || note == null)
                throw new InvalidOperationException("Unsupported BetterTraitTooltips layout");
        }

        internal static void UpdateSheet(object __instance, int __0)
        {
            foreach (var bonus in All)
            {
                if (__0 != bonus.Trait) continue;
                ((IList)__instance).Clear();
                bonusRow.Invoke(__instance,new object[]{bonus.StatType,1f,""});
                secondsRow.Invoke(__instance,new object[]{Loc.Get("Duration", "Effect duration"),(float)Duration});
                description.SetValue(__instance,Loc.Format("KillGrowth", "The bonus grows with each kill {0}. Maximum +{1}.", bonus.Condition, Cap));
                note.SetValue(__instance,Refresh(bonus.Condition));
                return;
            }
        }
    }
}
