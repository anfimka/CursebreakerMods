using System;
using System.Globalization;
using Ability = AbilityHandler.Ability;
using Skill = SkillsHandler.SkillType;
using Stat = StatsHandler.StatType;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Check")]

#if TRAIT_PREVIEW
namespace BetterTraitTooltips
#else
namespace BetterAbilityTooltips
#endif
{
#if TRAIT_PREVIEW
    internal static class Duration
#else
    public static class Duration
#endif
    {
        // Optional integration. The gameplay mod owns the formula and calls it at cast time too.
        public static Func<Player, Ability, float, float> Resolver { get; set; }

        public static float Seconds(Player player, Ability ability)
        {
            float seconds = BaseSeconds(ability.abilityId);
            var resolve = Resolver;
            if (resolve == null) return seconds;
            try
            {
                float value = resolve(player, ability, seconds);
                if (value >= 0 && !float.IsInfinity(value)) return value;
            }
            catch (Exception ex) { Plugin.Warn(ex); }
            return seconds;
        }

        // UnitAttacks.AbilityAttackHit: effect lifetime, not projectile delay or cooldown.
        public static float BaseSeconds(int id)
        {
            switch (id)
            {
                case 256: case 259: return 1;
                case 30: case 79: case 80: case 81: case 129: case 202: case 217: case 218:
                case 249: case 275: case 276: case 288: case 297: return 2;
                case 15: case 126: case 138: case 158: case 235: case 254: case 287: return 3;
                case 27: case 82: case 85: case 86: case 104: case 110: case 141: return 4;
                case 23: case 109: case 113: case 293: case 357: return 5;
                case 72: case 292: case 336: return 6;
                case 295: return 7;
                case 13: case 14: case 33: case 34: case 41: case 71: case 142:
                case 212: case 250: case 291: case 345: return 10;
                case 131: case 248: return 15;
                case 32: case 57: case 88: case 128: case 213: case 341:
                case 347: case 348: case 349: return 20;
                case 83: case 84: case 92: case 93: case 102: case 148: return 30;
                case 10: case 68: case 69: case 150: case 151: case 152:
                case 156: case 338: case 352: return 60;
                case 206: return 90;
                case 111: case 155: case 157: return 120;
                case 99: return 600;
                default: return 0;
            }
        }

        internal static string Format(float seconds)
        {
            return seconds > 0 ? seconds.ToString("0.##", Loc.Culture) + Loc.Get("SecondsSuffix", " s") : null;
        }
    }

    internal struct Damage
    {
        internal static readonly Func<Ability, int> SpellBonus = (Func<Ability, int>)Delegate.CreateDelegate(
            typeof(Func<Ability, int>), typeof(Calculations).GetMethod("DamageFromSpellLevel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static));
        internal Stat StatType;
        internal float Low, High;
        internal bool Rage, Strong, Stealth, Staff;
        internal float FrozenBonus;

        internal static bool Source(int id, out Stat stat)
        {
            switch (id)
            {
                case 5: case 8: case 9: case 10: case 16: case 17: case 18: case 20:
                case 23: case 32: case 34: case 41: case 63: case 65: case 68: case 76: case 83:
                case 90: case 92: case 94: case 97: case 98: case 101: case 109: case 110:
                case 112: case 113: case 114: case 125: case 126: case 129: case 131:
                case 134: case 135: case 136: case 137: case 139: case 142: case 158:
                case 213: case 249: case 251: case 287: case 288: case 291: case 341:
                case 292: case 293: case 335: case 336: case 338: case 340: case 343:
                case 347: case 348: case 349: case 358: case 359: case 367: case 368:
                    stat = Stat.damageMagical; return true;
                case 6: case 26: case 46: case 72: case 130: case 201: case 202:
                case 203: case 209: case 218: case 237: case 248: case 250: case 254: case 255:
                case 256: case 257: case 274: case 350: case 352: case 363: case 365: case 366:
                    stat = Stat.damageRanged; return true;
                case 24: case 25: case 27: case 28: case 45: case 47: case 61: case 64:
                case 84: case 95: case 100: case 104: case 111: case 132: case 138: case 141:
                case 210: case 211: case 212: case 217: case 235: case 236: case 240: case 241: case 244: case 258:
                case 259: case 297: case 345: case 346: case 362:
                    stat = Stat.damagePhysical; return true;
                default: stat = default(Stat); return false;
            }
        }

        internal string Read(Player p, Ability ability, bool previewUnlock = false)
        {
            int id = ability.abilityId;
            if (!Source(id, out StatType)) return null;
            if (id == 65) return ((int)(p.currentHealth * .5f)).ToString();
            if (id == 341) return "+" + (int)p.stats.GetStatValue(Stat.damageMagical);
            var traits = Traits.instance;
            if (!previewUnlock && (id == 10 || id == 68) && (traits == null || !traits.HasTrait(id == 10 ? 241 : 242)))
                return null;

            Skill skill = StatType == Stat.damageMagical ? Skill.magic :
                StatType == Stat.damageRanged ? Skill.archery : id == 259 ? Skill.defence : Skill.swordsmanship;
            int level = p.levels.GetSkill(skill).GetLevel();
            int bonus = Calculations.DamageFromLevel(level);
            float basis = p.stats.GetStatValue(StatType);
            if (id == 92)
            {
                int highest = Math.Max(p.levels.GetSkill(Skill.archery).GetLevel(), p.levels.GetSkill(Skill.alchemy).GetLevel());
                basis = Math.Max(2, highest / 5);
            }
            else if (skill == Skill.magic)
            {
                // Both periodic effects use the spell selected at the time of each tick.
                var spell = (id == 109 || id == 338) && p.attacks != null ? p.attacks.currentAbility : ability;
                basis += SpellBonus(spell);
            }
            if (id != 92) basis += bonus;
            if (id == 9) basis = 2 + level;
            if (id == 25) basis = Math.Max(1, bonus) * 1.5f;
            Low = High = (int)basis;
            if (skill == Skill.archery && id != 248 && id != 350 && id != 365 && id != 366)
            {
                bool crossbow = id == 46 || id == 201 || id == 202 || id == 203 || id == 363;
                Ranged(basis, crossbow, p.attacks == null ? -1 : TargetDistance(p), ability.attackDistance);
                if ((id == 6 || id == 46 || id == 363) && p.buffs.HasBuff(109))
                    FrozenBonus = p.stats.GetStatValue(Stat.damageMagical);
            }
            if (id == 16 || id == 17 || id == 20 || id == 135 || id == 136 || id == 137)
            {
                var weapon = p.equipment.GetEquippedItem(ItemHandler.ItemType.weapon);
                Staff = weapon != null && weapon.abilityId == id;
            }
            Strong = traits != null && traits.HasTrait(24);
            Rage = id != 9 && p.buffs.HasBuff(79);
            Stealth = id == 61 && p.buffs.HasBuff(17);
            bool behind = id == 236 && p.attacks != null && p.attacks.attackTarget != null &&
                OlipaRuntimeUtils.UnitIsBehindTarget(p, p.attacks.attackTarget);
            return Range(id, behind);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static float TargetDistance(Player p)
        {
            var target = p.attacks.attackTarget;
            return target == null || target.dead ? -1 : Vector3.Distance(p.transform.position, target.transform.position);
        }

        internal void Ranged(float basis, bool crossbow, float distance, float reach)
        {
            float cap = crossbow ? 2 : 1.5f;
            Low = (int)basis;
            High = (int)(basis * cap);
            if (distance < 0 || reach <= 0) return;
            float factor = crossbow ? 2 * (1 - distance / reach) : 1.5f * distance / reach;
            Low = High = (int)(basis * Math.Max(1, Math.Min(cap, factor)));
        }

        // Preserve the game's order of truncation, including fractional projectile multipliers.
        private float Power(int id, float value)
        {
            switch (id)
            {
                case 10: case 68: return (int)(value * 1.25f + 2);
                case 16: case 17: case 20: case 135: case 136: case 137:
                    return Staff ? (int)(value * .85f) : value;
                case 32: case 41: case 213: case 347: case 348: case 349: return (int)(value * .5f);
                case 61: return Stealth ? 1 + (int)(value * 1.25f) : value;
                case 72: return (int)(value * .2f);
                case 76: return value + 2;
                case 83: return (int)(value * 1.5f);
                case 90: return value + 5;
                case 95: return Math.Max(1, value);
                case 101: case 130: case 132: return (int)(value * 1.25f);
                case 139: return (int)(value * 1.6f);
                case 203: return value * 2.5f;
                case 248: case 255: return value * 1.5f;
                case 251: case 297: case 350: return value * 1.25f;
                case 129: case 258: case 259: case 345: case 358: return value * 2;
                case 340: return (int)(value * .25f);
                case 352: return value * .5f;
                case 365: return value * 1.15f;
                case 366: return value * 1.3f;
                default: return value + FrozenBonus;
            }
        }

        internal string Range(int id, bool behind = false)
        {
            float min = Power(id, Low), max = Power(id, High);
            if (id == 23) { min = 1; max = 3; }
            if (id == 287 || id == 288) { min = 60; max = 99; }
            if (id == 291) { min = 10; max = 19; }

            // DamageType 3 restores original damage after the random roll.
            bool fixedHit = behind || id == 18 || id == 248 || id == 255 || id == 297 || id == 350;
            float floor = 0;
            switch (id)
            {
                case 10: case 68: case 76: case 139: floor = .7f; break;
                case 27: case 28: case 46: case 83: case 104: case 138:
                case 235: case 363: floor = .8f; break;
                case 203: floor = .25f; break;
                case 210: floor = .5f; break;
            }
            if (!fixedHit)
            {
                if (Rage) { min *= 2; max *= 2; }
                if (floor > 0)
                {
                    min = (int)(min * floor);
                    max = (float)Math.Ceiling(max);
                }
                else
                {
                    // Default roll stays a float until the NPC perk and hit display.
                    min = min > 0 ? 1 : 0;
                    max = max > 0 ? (float)Math.Ceiling((max + 1) * (Strong ? 1.5f : 1)) - 1 : 0;
                    return Display((int)min, (int)max);
                }
            }
            float perk = Strong ? 1.5f : 1;
            return Display((int)(min * perk), (int)(max * perk));
        }

        private static string Display(int min, int max)
        {
            return min == max ? max.ToString() : min + "–" + max;
        }
    }
}
