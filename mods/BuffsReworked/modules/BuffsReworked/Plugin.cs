using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using Skill = SkillsHandler.SkillType;
using BepInEx;
using HarmonyLib;
using Ability = AbilityHandler.Ability;
using Buff = UnitBuffs.Buff;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Check")]

namespace BuffsReworked
{
    [BepInDependency("cursebreaker.modlocalization", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Id, "BuffsReworked", "1.3.0")]
    [BepInDependency("cursebreaker.betterabilitytooltips", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("cursebreaker.bettertraittooltips", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "cursebreaker.BuffsReworked";

        // Spell IDs and buff IDs occupy different namespaces. In particular spell 14
        // has the same translated name as 150 and must never trigger this mod.
        internal static readonly Dictionary<int, int> Effects = new Dictionary<int, int> {
            {10, 19}, {68, 20}, {150, 68}, {151, 69}, {152, 70}, {102, 39},
            {92, 35}, {341, 109}
        };

        internal static int Seconds(int level)
        {
            if (level >= 100) return 0;
            return (int)Math.Round(60 * Math.Pow(1.035, Math.Max(0, level - 1)));
        }

        internal static int Lifetime(Player player, int abilityId)
        {
            int level = player.levels.GetSkill(abilityId == 92 ? Skill.alchemy : Skill.magic).GetLevel();
            if (abilityId == 92 || abilityId == 341)
                level = Math.Max(level, player.levels.GetSkill(Skill.archery).GetLevel());
            return Seconds(level);
        }

        private void Awake()
        {
            var harmony = new Harmony(Id);
            try
            {
                harmony.Patch(AccessTools.Method(typeof(AbilityHandler), "ManualStart"),
                    postfix: new HarmonyMethod(typeof(Plugin), "Configure"));
                harmony.Patch(AccessTools.Method(typeof(UnitAttacks), "AbilityAttackHit"),
                    postfix: new HarmonyMethod(typeof(Plugin), "AfterCast"),
                    transpiler: new HarmonyMethod(typeof(Plugin), "ArrowRecast"));
                harmony.Patch(AccessTools.Method(typeof(UnitBuffs), "RemoveBuffsOnDeath"),
                    postfix: new HarmonyMethod(typeof(Plugin), "AfterDeath"));
                harmony.Patch(AccessTools.Method(typeof(Traits), "NpcKilledByPlayer"),
                    transpiler: new HarmonyMethod(typeof(KillBonuses), "OnKill"));
                harmony.Patch(AccessTools.Method(typeof(Traits), "LoadTraitTemplates"),
                    postfix: new HarmonyMethod(typeof(KillBonuses), "Descriptions"));
                harmony.Patch(AccessTools.Method(typeof(BuffsHandler), "GetBuffActiveDescription"),
                    postfix: new HarmonyMethod(typeof(KillBonuses), "Active"));
            }
            catch (Exception ex)
            {
                harmony.UnpatchSelf();
                Logger.LogError(ex);
                return;
            }
            try { Tooltips.Install(harmony); }
            catch (Exception ex) { Logger.LogWarning(ex); }
            try { KillBonuses.InstallSheet(harmony); }
            catch (Exception ex) { Logger.LogWarning(ex); }
            Logger.LogInfo("BuffsReworked enabled");
        }

        internal static void Configure(AbilityHandler __instance)
        {
            foreach (var spell in __instance.abilities)
                if (spell != null && Effects.ContainsKey(spell.abilityId)) spell.cooldown = 30f;
        }

        // Vanilla toggles Flaming Arrows off. Keep the existing instance for AfterCast
        // without intercepting death, dispels or the target's separate burning effect.
        internal static IEnumerable<CodeInstruction> ArrowRecast(IEnumerable<CodeInstruction> instructions)
        {
            var remove = AccessTools.Method(typeof(UnitBuffs), "RemoveBuffs", new[] {typeof(int)});
            bool fire = false;
            int matches = 0;
            foreach (var instruction in instructions)
            {
                if (fire && instruction.Calls(remove))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(Plugin), "KeepPlayerArrows");
                    matches++;
                }
                fire = instruction.LoadsConstant(35);
                yield return instruction;
            }
            if (matches != 1) throw new InvalidOperationException("Unexpected Flaming Arrows recast logic");
        }

        internal static void KeepPlayerArrows(UnitBuffs buffs, int id)
        {
            var player = Player.instance;
            if (ReferenceEquals(player, null) || !ReferenceEquals(player.buffs, buffs))
                buffs.RemoveBuffs(id);
        }

        // Let the game apply stats and trigger traits once, then update the existing
        // timer. The two shields and the blessing skip AddBuff entirely on recast.
        internal static void AfterCast(UnitAttacks __instance)
        {
            var spell = __instance.currentAbility;
            int id;
            if (spell == null || !Effects.TryGetValue(spell.abilityId, out id)) return;
            var player = __instance.unit as Player;
            if (ReferenceEquals(player, null) || !ReferenceEquals(player, Player.instance)) return;
            var buff = player.buffs.GetBuff(id);
            if (buff != null) SetLifetime(buff, Lifetime(player, spell.abilityId));
        }

        internal static void SetLifetime(Buff buff, int seconds)
        {
            // Tick250 keeps nonpositive timers. UI_Buffs divides endTimer by totalTime.
            buff.endTimer = seconds;
            buff.totalTime = Math.Max(1, seconds);
            buff.saved = false;
        }

        internal static void AfterDeath(UnitBuffs __instance)
        {
            var player = Player.instance;
            if (ReferenceEquals(player, null) || !ReferenceEquals(player.buffs, __instance)) return;
            // During a tick the game queues all removals without changing list indices.
            if (__instance.duringLoop) return;
            // Vanilla removes entries in a forward loop and can skip adjacent buffs.
            foreach (int id in Effects.Values)
                if (__instance.HasBuff(id)) __instance.RemoveBuffs(id);
            foreach (var bonus in KillBonuses.All)
                if (__instance.HasBuff(bonus.Id)) __instance.RemoveBuffs(bonus.Id);
        }
    }
}
