using System;
using System.Collections.Generic;
using System.Globalization;
using Ability = AbilityHandler.Ability;
using Stat = StatsHandler.StatType;
using Skill = SkillsHandler.SkillType;

#if TRAIT_PREVIEW
namespace BetterTraitTooltips
#else
namespace BetterAbilityTooltips
#endif
{
    internal struct Line
    {
        internal readonly string Icon, Label, Value;
        internal Line(string icon, string label, string value)
        {
            Icon = icon;
            Label = label;
            Value = value;
        }
    }

    // Only read live stats. Casting and applying effects would spend resources and change the player.
    internal sealed class Preview : List<Line>
    {
        private const string Timer = "Common/Hourglass";
        private static string Number(float value)
        {
            return value.ToString("0.##", Loc.Culture);
        }

        private void StatRow(Stat type, string label, string value)
        {
            Add(new Line("StatIcons/" + type.ToString().ToLowerInvariant(), label, value));
        }

        private void Change(Stat type, string label, float value)
        {
#if TRAIT_PREVIEW
            label = Sheet.StatName(type);
#endif
            StatRow(type, label, (value > 0 ? "+" : "") + Number(value));
        }

        private void TimeRow(string label, float seconds)
        {
            if (seconds > 0) Add(new Line(Timer, label, Duration.Format(seconds)));
        }

        internal static string HomeCooldown(bool hasItem, bool hasTrait)
        {
            // HomecomingAbilityHandler.Teleport selects the destination after the book tooltip.
            return hasItem ? Loc.Get("HomeFast", "2 s") : hasTrait ? Loc.Get("HomeBoth", "2 / 600 s") : Loc.Get("HomeNormal", "600 s");
        }

        internal void Read(Player p, Ability ability)
        {
            Clear();
            int id = ability.abilityId;
            if (id == 103)
            {
                bool quick = UI_Inventory.instance != null && UI_Inventory.instance.HasItem(1019);
                bool local = Traits.instance != null && Traits.instance.HasTrait(1201);
                Add(new Line("Common/Cooldown", Loc.Get("Cooldown", "Cooldown"), HomeCooldown(quick, local)));
                return;
            }
            if (ability.specialPowerRequirement > 0)
                StatRow(Stat.power, Loc.Get("EnergyCost", "Energy cost"), ability.specialPowerRequirement.ToString());
            var hit = new Damage();
            string damage = hit.Read(p, ability);
            if (damage != null)
#if TRAIT_PREVIEW
                StatRow(hit.StatType, Sheet.StatName(hit.StatType) + (id == 244 ? Loc.Get("PerHit", " per hit") : ""), damage);
#else
                StatRow(hit.StatType, DamageLabel(id), damage);
#endif
            TimeRow(DurationLabel(id), Duration.Seconds(p, ability));
            Details(p, ability, hit);
            Area(id, damage != null);
        }

        private static string DamageLabel(int id)
        {
            switch (id)
            {
                case 65: return Loc.Get("SelfDamage", "Self damage");
                case 92: case 109: case 338: return Loc.Get("DamagePerTick", "Damage per tick");
                case 341: return Loc.Get("ArrowDamage", "Arrow damage");
                case 244: return Loc.Get("DamagePerHit", "Damage per hit");
                case 251: case 287: case 292: case 336: case 350: return Loc.Get("ProjectileDamage", "Projectile damage");
                default: return Loc.Get("Damage", "Damage");
            }
        }

        private static string DurationLabel(int id)
        {
            switch (id)
            {
                case 23: case 113: case 138: case 218: case 288: return Loc.Get("Stun", "Stun");
                case 72: case 142: case 254: case 287: case 292: case 336: return Loc.Get("Root", "Root");
                case 27: case 104: case 129: case 158: case 202: case 217:
                case 235: case 249: case 256: case 259: case 297: return Loc.Get("Knockback", "Knockback");
                case 33: case 248: return Loc.Get("HealingBlocked", "Healing blocked");
                case 34: return Loc.Get("Burning", "Burning");
                case 141: return Loc.Get("Bleeding", "Bleeding");
                case 84: case 111: case 212: return Loc.Get("Poison", "Poison");
                case 41: return Loc.Get("ManaDrain", "Mana drain");
                case 250: return Loc.Get("ShardLifetime", "Shard lifetime");
                case 83: case 32: case 347: case 348: case 349: return Loc.Get("Weakness", "Weakness");
                case 110: case 291: case 293: return Loc.Get("Slow", "Slow");
                default: return Loc.Get("Duration", "Effect duration");
            }
        }

        private void Area(int id, bool damaging)
        {
            float radius;
            switch (id)
            {
                case 10: case 68:
                    if (!damaging) return;
                    radius = 3; break;
                case 34: case 76: case 83: case 90: case 98: case 109: case 129:
                case 158: case 244: case 341: radius = 3; break;
                case 95: case 250: case 350: radius = 2; break;
                case 139: radius = 5; break;
                case 251: case 292: case 336: radius = 1.25f; break;
                case 257: radius = 2.5f; break;
                case 287: radius = 4; break;
                case 291: radius = 20; break;
                case 338: radius = 15; break;
                default: return;
            }
            Add(new Line("Common/bonusStar", Loc.Get("Radius", "Radius"), Number(radius) + Loc.Get("MetresSuffix", " m")));
        }

        internal static readonly string ManaLabel = Loc.Get("ManaRestoration", "Mana Restoration");

        private static string MeditationRate(int level)
        {
            return "+" + Number((1 + level / 10) / 5f) + Loc.Get("RateSuffix", " units/s");
        }

        internal static string MeditationNote(Player p)
        {
            string growth = Loc.Get("StartsAt02ManaPer", "Starts at +0.2 mana per second. Every 10 Sorcery levels add another 0.2 mana per second.");
            if (ReferenceEquals(p, null)) return growth;
            int next = (Magic(p) / 10 + 1) * 10;
            return next > 100 ? growth : growth + Loc.Format("NextBonus", " At level {0} the bonus reaches {1}.", next, MeditationRate(next));
        }

        private static int Magic(Player p)
        {
            return p.levels.GetSkill(Skill.magic).GetLevel();
        }

        // UnitBuffs.BuffEffects stores the original bonus. Reusing it avoids counting
        // the shield itself when the ability is inspected again during its lifetime.
        private static int Shield(Player p, int buff, Stat defence)
        {
            var active = p.buffs.GetBuff(buff);
            return active != null ? (int)active.amount :
                (int)(5 + Math.Abs(p.stats.GetStatValue(defence)) * .5f);
        }

        private void Armour(int value)
        {
            Change(Stat.resistancePhysical, Loc.Get("MeleeProtection", "Melee Protection"), value);
            Change(Stat.resistanceRanged, Loc.Get("RangedProtection", "Ranged Protection"), value);
        }

        internal static float Heal(Player p, int id, bool doubleHeal)
        {
            // UnitAttacks.AbilityAttackHit truncates the level term before gear bonuses.
            float bonus = p.stats.GetStatValue(Stat.healing);
            float hp = p.stats.GetStatValue(Stat.health);
            float amount;
            switch (id)
            {
                case 12: amount = ((int)(5 + .6f * Magic(p)) + bonus) * (doubleHeal ? 2 : 1); break;
                case 13: case 109: amount = (int)(2 + .1f * Magic(p)) + bonus; break;
                case 33: amount = (int)hp * .6f; break;
                case 73: amount = hp; break;
                case 88: amount = Math.Max(1, (int)(hp * .015f)); break;
                case 133: amount = (int)(10 + .8f * Magic(p)) + bonus; break;
                case 205: amount = hp / 100 * 10 + bonus; break;
                default: throw new ArgumentOutOfRangeException("id");
            }
            // Unit.AddHealth, before capping by missing health.
            if (p.buffs.HasBuff(92)) return 0;
            return p.buffs.HasBuff(114) ? amount * .5f : amount;
        }

        private void Details(Player p, Ability ability, Damage hit)
        {
            int id = ability.abilityId;
            switch (id)
            {
                case 10:
                    Change(Stat.resistanceMagical, Loc.Get("SpellResistance", "Spell Resistance"), Shield(p, 19, Stat.resistanceMagical));
                    break;
                case 68:
                    Armour(Shield(p, 20, Stat.resistancePhysical));
                    break;
                case 69:
                    Change(Stat.resistanceRanged, Loc.Get("RangedProtection", "Ranged Protection"), Shield(p, 21, Stat.resistanceRanged));
                    break;
                case 12: case 13: case 33: case 73: case 88: case 109: case 133: case 205:
                    bool periodic = id == 13 || id == 88 || id == 109;
                    bool doubled = id == 12 && Traits.instance != null && Traits.instance.HasTrait(293);
                    StatRow(Stat.healing, periodic ? Loc.Get("HealingPerSecond", "Healing per second") : Loc.Get("HealthRestored", "Health restored"), Number(Heal(p, id, doubled)));
                    if (id == 88) Change(Stat.mana, Loc.Get("ManaPerSecond", "Mana per second"), Math.Max(1, (int)(p.stats.GetStatValue(Stat.mana) * .03f)));
                    break;
                case 67:
                    StatRow(Stat.healing, Loc.Get("AllyHealing", "Ally healing"), Number((int)(p.stats.GetStatValue(Stat.damageMagical)
                        + Damage.SpellBonus(ability) + Calculations.DamageFromLevel(Magic(p)))));
                    break;
                case 65: Change(Stat.mana, Loc.Get("Mana", "Mana"), (int)(p.currentHealth * .5f)); break;
                case 14: case 150: Change(Stat.damagePhysical, Loc.Get("MeleeDamage", "Melee Damage"), 1 + Magic(p) / 10); break;
                case 151: Change(Stat.damageRanged, Loc.Get("RangedDamage", "Ranged Damage"), 1 + Magic(p) / 10); break;
                case 152:
                    StatRow(Stat.manaregen, ManaLabel, MeditationRate(Magic(p)));
                    break;
                case 102: Change(Stat.DamageVsUndead, Loc.Get("DamageVsUndead", "Damage vs undead"), 3 + Magic(p) / 10); break;
                case 15: Change(Stat.movementSpeed, Loc.Get("MovementSpeed", "Movement Speed"), 4); break;
                case 156: Change(Stat.movementSpeed, Loc.Get("MovementSpeed", "Movement Speed"), 1); break;
                case 93:
                    Change(Stat.damagePhysical, Loc.Get("MeleeDamage", "Melee Damage"), 3);
                    Change(Stat.health, Loc.Get("MaxHealth", "Max health"), 10);
                    break;
                case 275: Armour(200); break;
                case 79: Change(Stat.resistanceRanged, Loc.Get("RangedProtection", "Ranged Protection"), 200); break;
                case 80: case 276: Change(Stat.resistanceMagical, Loc.Get("SpellResistance", "Spell Resistance"), 200); break;
                case 81: Change(Stat.resistancePhysical, Loc.Get("MeleeProtection", "Melee Protection"), 200); break;
                case 295:
                    Change(Stat.damagePhysical, Loc.Get("MeleeDamage", "Melee Damage"), 40);
                    Change(Stat.accuracyPhysical, Loc.Get("MeleeAccuracy", "Melee Accuracy"), 500);
                    Change(Stat.movementSpeed, Loc.Get("MovementSpeed", "Movement Speed"), 2);
                    Change(Stat.resistancePhysical, Loc.Get("AllDefences", "All defences"), -600);
                    break;
                case 357: Change(Stat.resistancePhysical, Loc.Get("AllDefences", "All defences"), 300); break;
                case 32: case 213: Change(Stat.resistancePhysical, Loc.Get("TargetDefences", "Target defences"), -20); break;
                case 218:
                    Change(Stat.resistancePhysical, Loc.Get("TargetDefences", "Target defences"), -300);
                    TimeRow(Loc.Get("Weakness", "Weakness"), 8);
                    break;
                case 83: Change(Stat.resistancePhysical, Loc.Get("TargetMeleeProtection", "Target melee protection"), -20 - Magic(p) / 10 * 10); break;
                case 347: Change(Stat.resistanceMagical, Loc.Get("TargetSpellResistance", "Target spell resistance"), -300); break;
                case 348: Change(Stat.resistancePhysical, Loc.Get("TargetMeleeProtection", "Target melee protection"), -300); break;
                case 349: Change(Stat.resistanceRanged, Loc.Get("TargetRangedProtection", "Target ranged protection"), -300); break;
                case 352: StatRow(Stat.healing, Loc.Get("TargetHealing", "Target healing"), "−50%"); break;
                case 110: case 291: case 293: case 338:
                    Change(Stat.movementSpeed, Loc.Get("TargetSpeed", "Target speed"), -2);
                    if (id == 338) { TimeRow(Loc.Get("AttackInterval", "Attack interval"), 2); TimeRow(Loc.Get("Slow", "Slow"), 5); }
                    break;
                case 341:
                    Change(Stat.movementSpeed, Loc.Get("TargetSpeed", "Target speed"), -3);
                    TimeRow(Loc.Get("Slow", "Slow"), 2);
                    break;
                case 41: Change(Stat.mana, Loc.Get("TargetManaPerSecond", "Target mana per second"), -(int)(hit.Low * .5f)); break;
                case 34: case 141:
                    int tick = (int)(hit.Low * (id == 34 ? .1f : .5f));
                    var dot = new Damage { Low = tick, High = tick, Strong = hit.Strong };
                    StatRow(hit.StatType, Loc.Get("DamagePerTick", "Damage per tick"), dot.Range(0));
                    break;
                case 84:
                    StatRow(Stat.damagePhysical, Loc.Get("PoisonChance", "Poison chance"), Number(9.9f) + "%");
                    StatRow(Stat.damagePhysical, Loc.Get("PoisonOver5S", "Poison over 5 s"), Number(Math.Max(1, (int)(hit.Low * .1f))));
                    break;
                case 212: StatRow(Stat.damagePhysical, Loc.Get("PoisonPerSecond", "Poison per second"), Number((int)(hit.Low * .2f))); break;
                case 90:
                    TimeRow(Loc.Get("StunUndead", "Stun undead"), 4);
                    TimeRow(Loc.Get("KnockBackUndead", "Knock back undead"), 2);
                    break;
                case 92: TimeRow(Loc.Get("Burning", "Burning"), 5); break;
                case 244: StatRow(Stat.damagePhysical, Loc.Get("Hits", "Hits"), "2"); break;
                case 251: StatRow(Stat.damageMagical, Loc.Get("Projectiles", "Projectiles"), "4"); break;
                case 287: StatRow(Stat.damageMagical, Loc.Get("Projectiles", "Projectiles"), "5"); break;
                case 249: TimeRow(Loc.Get("SelfHealingBlocked", "Self healing blocked"), 15); break;
                case 250:
                    int count = 0;
                    foreach (var buff in p.buffs.buffs)
                        if (buff != null && buff.typeId == 93) count++;
                    StatRow(Stat.damageMagical, Loc.Get("CurrentShards", "Current shards"), count.ToString());
                    if (count == 2) Change(Stat.resistancePhysical, Loc.Get("MeleeProtectionFor5S", "Melee protection for 5 s"), -50);
                    if (count == 4 || count == 7) TimeRow(Loc.Get("SelfRoot", "Self root"), count == 4 ? 6 : 20);
                    break;
                case 288:
                    Add(new Line("Common/bonusStar", Loc.Get("FirstHitRadius", "First hit radius"), Loc.Get("FirstRadius", "6 m")));
                    Add(new Line("Common/bonusStar", Loc.Get("ChainLightningRadius", "Chain lightning radius"), Loc.Get("ChainRadius", "20 m")));
                    break;
                case 248: case 359: case 366: StatRow(Stat.healing, Loc.Get("LifeSteal", "Life steal"), "100%"); break;
                case 20: case 135:
                    if (Traits.instance != null && Traits.instance.HasTrait(240))
                        StatRow(Stat.healing, Loc.Get("LifeSteal", "Life steal"), "100%");
                    break;
                case 76:
                    if (Traits.instance != null && Traits.instance.HasTrait(239))
                        StatRow(Stat.healing, Loc.Get("LifeSteal", "Life steal"), "25%");
                    break;
            }
        }
    }
}
