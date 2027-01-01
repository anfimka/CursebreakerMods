using System;
using Stat = StatsHandler.StatType;

namespace BetterTraitTooltips
{
    internal sealed partial class Sheet
    {
        // StatsHandler.GetStatName keys translated in CursebreakerRu.
        internal static string StatName(Stat type)
        {
            switch (type)
            {
                case Stat.health: return Loc.Get("Health", "Health");
                case Stat.mana: return Loc.Get("Mana", "Mana");
                case Stat.manaregen: return Preview.ManaLabel;
                case Stat.healthregen: return Loc.Get("HealthRegeneration", "Health Regeneration");
                case Stat.healing: return Loc.Get("Healing", "Healing");
                case Stat.critical: return Loc.Get("CriticalStrike", "Critical Strike");
                case Stat.power: return Loc.Get("Energy", "Energy");
                case Stat.movementSpeed: return Loc.Get("MovementSpeed", "Movement Speed");
                case Stat.accuracyPhysical: return Loc.Get("MeleeAccuracy", "Melee Accuracy");
                case Stat.accuracyRanged: return Loc.Get("RangedAccuracy", "Ranged Accuracy");
                case Stat.accuracyMagical: return Loc.Get("SpellAccuracy", "Spell Accuracy");
                case Stat.damagePhysical: return Loc.Get("MeleeDamage", "Melee Damage");
                case Stat.damageRanged: return Loc.Get("RangedDamage", "Ranged Damage");
                case Stat.damageMagical: return Loc.Get("SpellDamage", "Spell Damage");
                case Stat.resistancePhysical: return Loc.Get("MeleeProtection", "Melee Protection");
                case Stat.resistanceRanged: return Loc.Get("RangedProtection", "Ranged Protection");
                case Stat.resistanceMagical: return Loc.Get("SpellResistance", "Spell Resistance");
                default: return StatsHandler.instance.GetStatName(type);
            }
        }

        internal static string Rate(float value)
        {
            return (value > 0 ? "+" : "") + Number(value) + Loc.Get("RateSuffix", " units/s");
        }

        // Unit.HealthRegen rounds the whole tick up. Compare the same equipment
        // with and without this trait, even when it has already been learned.
        private void HealthRate(Player p, bool faster)
        {
            Dynamic = true;
            if (ReferenceEquals(p, null) || ReferenceEquals(p.stats, null) || ReferenceEquals(p.buffs, null))
            {
                Note = faster ? Loc.Get("RegenerationTriggersEvery75S", "Regeneration triggers every 7.5 s instead of 15 s and restores 1 extra HP per tick.")
                    : Loc.Get("TheIncreaseDependsOnHowHealth", "The increase depends on how health per tick is rounded.");
                return;
            }
            var traits = Traits.instance;
            bool hasFast = !ReferenceEquals(traits, null) && traits.HasTrait(11);
            bool learned = !ReferenceEquals(traits, null) && traits.HasTrait(TraitId);
            float basis = p.stats.GetStatValue(Stat.healthregen);
            if (!faster && learned) basis -= .5f;
            float scale = p.buffs.HasBuff(90) || p.buffs.HasBuff(92) ? 0 : p.buffs.HasBuff(114) ? .5f : 1;
            bool fastBefore = !faster && hasFast;
            float before = Math.Max(0, (float)Math.Ceiling(basis) + (fastBefore ? 1 : 0)) * scale;
            float after = Math.Max(0, (float)Math.Ceiling(basis + (faster ? 0 : .5f)) + (faster || hasFast ? 1 : 0)) * scale;
            float interval = faster || hasFast ? 7.5f : 15;
            float delta = after / interval - before / (fastBefore ? 7.5f : 15);
            Row(StatName(Stat.healthregen), Rate(delta), "StatIcons/healthregen");
            Note = Loc.Get("AveragePerSecondWithoutTheTrait", "Average per second. Without the trait, ") + Number(before) + Loc.Get("HealthPerInterval", " HP every ") +
                Number(fastBefore ? 7.5f : 15) + Loc.Get("SWithTheTrait", " s. With the trait, ") + Number(after) + Loc.Get("HealthPerInterval", " HP every ") + Number(interval) + Loc.Get("SecondsEnd", " s. ") +
                (scale == 0 ? Loc.Get("RegenerationIsTemporarilyBlocked", "Regeneration is temporarily blocked.") : Loc.Get("TheGameRoundsHealthPerTick", "The game rounds health per tick up."));
        }
    }
}
