using System;
using System.Globalization;
using Stat = StatsHandler.StatType;
using Skill = SkillsHandler.SkillType;

namespace BetterInventory
{
    // One snapshot per hovered stat. UnitStats already contains equipment and passive bonuses.
    public sealed class Details
    {
        public float Value, Current;
        public int Level, AttackBonus;
        public bool Innate, Blocked, Halved, NoDefence, OutdoorsBonus, IndoorBuff, DoubleHeal;
        public bool Poisoned, Recovery, Bow, Crossbow, Ambush, Rage, StrongHits, Pathfinding;
        public string HealName;
        public float ForcedSpeed;

        public static Details Read(Player p, Stat type)
        {
            var d = new Details { Value = p.stats.GetStatValue(type) };
            var traits = Traits.instance;
            var buffs = p.buffs;
            switch (type)
            {
                case Stat.health:
                case Stat.healthregen:
                case Stat.healing:
                    d.Current = p.currentHealth;
                    d.Innate = traits.HasTrait(Traits.Innateregen11);
                    d.Blocked = buffs.HasBuff(92) || (type == Stat.healthregen && buffs.HasBuff(90));
                    d.Halved = buffs.HasBuff(114);
                    d.Poisoned = traits.HasTrait(Traits.PermanentAntiRegen4);
                    d.Recovery = traits.HasTrait(252);
                    if (type == Stat.healing)
                    {
                        d.Level = p.levels.GetSkill(Skill.magic).GetLevel();
                        d.DoubleHeal = traits.HasTrait(293);
                        var spell = AbilityHandler.instance.GetAbility(12);
                        if (spell != null) d.HealName = spell.name;
                    }
                    break;
                case Stat.mana: d.Current = p.currentMana; break;
                case Stat.power: d.Current = p.currentSpecialPower; break;
                case Stat.accuracyPhysical:
                case Stat.accuracyRanged:
                case Stat.accuracyMagical:
                    bool melee = type == Stat.accuracyPhysical, magic = type == Stat.accuracyMagical;
                    d.Level = p.levels.GetSkill(melee ? Skill.swordsmanship : magic ? Skill.magic : Skill.archery).GetLevel();
                    bool indoors = MapsHandler.instance.GetMap().indoors;
                    d.OutdoorsBonus = !indoors && traits.HasTrait(melee ? 265 : magic ? 266 : 267);
                    d.IndoorBuff = indoors && buffs.HasBuff(76);
                    break;
                case Stat.resistancePhysical:
                case Stat.resistanceMagical:
                case Stat.resistanceRanged:
                    d.NoDefence = traits.HasTrait(Traits.Daredevil28);
                    break;
                case Stat.damagePhysical:
                case Stat.damageMagical:
                case Stat.damageRanged:
                    d.Level = p.levels.GetSkill(type == Stat.damagePhysical ? Skill.swordsmanship :
                        type == Stat.damageMagical ? Skill.magic : Skill.archery).GetLevel();
                    d.AttackBonus = Calculations.DamageFromLevel(d.Level);
                    d.Rage = buffs.HasBuff(79);
                    d.Ambush = traits.HasTrait(264);
                    d.StrongHits = traits.HasTrait(24);
                    if (type == Stat.damageRanged)
                    {
                        var weapon = p.equipment.GetEquippedItem(ItemHandler.ItemType.weapon);
                        if (weapon != null && weapon.itemCategory != null)
                        {
                            d.Bow = weapon.itemCategory.Contains(ItemHandler.ItemCategory.bow);
                            d.Crossbow = weapon.itemCategory.Contains(ItemHandler.ItemCategory.crossbow);
                        }
                    }
                    break;
                case Stat.movementSpeed:
                    d.Pathfinding = buffs.HasBuff(75);
                    if (buffs.HasBuff(17)) d.ForcedSpeed = 2.5f;
                    else if (buffs.HasBuff(22) && buffs.GetBuff(22).amount > 1) d.ForcedSpeed = 1.5f;
                    break;
            }
            return d;
        }

        private static readonly CultureInfo DisplayCulture = Loc.Culture;
        private static string N(double n) { return n.ToString("0.##", DisplayCulture); }
        private static string Signed(double n) { return (n > 0 ? "+" : "") + N(n); }

        public string Describe(Stat type)
        {
            switch (type)
            {
                case Stat.health:
                    float cap = Innate ? (int)(Value * .5f) : Value;
                    return Loc.Format("HealthPool", "Health {0} of {1}", N(Current), N(cap)) +
                        (Innate ? Loc.Get("YourPerkCapsHealthAtHalf", "\nYour perk caps health at half of ") + N(Value) + Loc.Get("HealthUnitPeriod", " HP.") : "") +
                        (Recovery ? Loc.Get("AfterCombatYourPerkRestoresUp", "\nAfter combat, your perk restores up to ") + N((int)Math.Max(1, Value * .2f)) + Loc.Get("HealthUnitPeriod", " HP.") : "") +
                        (Blocked ? Loc.Get("HealingIsTemporarilyBlocked", "\nHealing is temporarily blocked.") : Halved ? Loc.Get("HealingReceivedIsHalved", "\nHealing received is halved.") : "");
                case Stat.healthregen:
                    double amount = Math.Max(0, Math.Ceiling(Value) + (Innate ? 1 : 0));
                    if (Halved) amount *= .5;
                    if (Blocked) amount = 0;
                    double interval = Innate ? 7.5 : 15;
                    return (Blocked ? Loc.Get("RegenerationIsTemporarilyBlocked", "Regeneration is temporarily blocked.") :
                        N(amount) + Loc.Get("HPEvery", " HP every ") + N(interval) + Loc.Get("SecondsPeriod", " s.")) +
                        (Innate ? Loc.Get("YourPerkAdds1HPPer", "\nYour perk adds 1 HP per tick and halves the interval.") : "") +
                        (Halved && !Blocked ? Loc.Get("IncludesThe50HealingReduction", "\nIncludes the 50% healing reduction.") : "") +
                        (Poisoned ? Loc.Get("YourPerkDrains1HPEvery", "\nYour perk drains 1 HP every 60 s.") : "");
                case Stat.mana:
                    return Loc.Format("ManaPool", "Mana {0} of {1}.\nUsed to cast spells.", N(Current), N(Value));
                case Stat.manaregen:
                    float rate = .1f + Value / 5f;
                    return Loc.Get("Average", "Average ") + N(Math.Max(0,rate)) + Loc.Get("ManaPerSecondFractionsCarryOver", " mana per second.\nFractions carry over.");
                case Stat.power:
                    return Loc.Get("EnergyPrefix", "Energy ") + N(Current) + Loc.Get("Of100Restores10Every10", " of 100.\nRestores 10 every 10 s. Used for special attacks.");
                case Stat.resistancePhysical:
                case Stat.resistanceMagical:
                case Stat.resistanceRanged:
                    if (NoDefence) return Loc.Get("YourPerkSkipsTheUsualDefence", "Your perk skips the usual defence check against the attacker's accuracy.");
                    return Loc.Get("DefenceRating", "Defence rating ") + N(Value) + Loc.Get("TheGameComparesYourDefenceRoll", ".\nThe game compares your defence roll with the attacker's accuracy roll. A higher roll lets you dodge a normal hit.");
                case Stat.accuracyPhysical:
                case Stat.accuracyMagical:
                case Stat.accuracyRanged:
                    float accuracy = Math.Max(1, Value + Level);
                    if (OutdoorsBonus) accuracy += 50;
                    if (IndoorBuff) accuracy *= 2;
                    return Loc.Get("TotalAccuracy", "Total accuracy ") + N(accuracy) + Loc.Get("StatPrefix", "\nStat ") + N(Value) + Loc.Get("SkillLevel", ", skill level ") + Level + "." +
                        (OutdoorsBonus ? Loc.Get("YourPerkAdds50Outdoors", "\nYour perk adds 50 outdoors.") : "") +
                        (IndoorBuff ? Loc.Get("AnActiveEffectDoublesAccuracyIndoors", "\nAn active effect doubles accuracy indoors.") : "") +
                        Loc.Get("CheckedAgainstTheTargetSDefence", "\nChecked against the target's defence. A large advantage grants extra damage rolls.");
                case Stat.damagePhysical:
                case Stat.damageMagical:
                case Stat.damageRanged:
                    float basis = Value + AttackBonus;
                    string result = Loc.Get("BaseDamage", "Base damage ") + (int)basis + Loc.Get("StatPrefix", "\nStat ") + N(Value) +
                        Loc.Get("SkillBonus", ", skill bonus +") + AttackBonus + Loc.Get("LevelParenthesis", " (lv. ") + Level + ").";
                    if (type == Stat.damageMagical)
                        result += Loc.Get("TheSpellSRequiredLevelAdds", "\nThe spell's required level adds to base damage.");
                    if (type == Stat.damageRanged && (Bow || Crossbow))
                        result += Crossbow ? Loc.Get("WithACrossbowAtCloseRange", "\nWith a crossbow at close range, up to ") + (int)(basis * 2) + Loc.Get("DamageUnit", " damage.") :
                            Loc.Get("WithABowAtMaximumRange", "\nWith a bow at maximum range, up to ") + (int)(basis * 1.5f) + Loc.Get("DamageUnit", " damage.");
                    if (Rage) result += Loc.Get("AnActiveEffectDoublesTheDamage", "\nAn active effect doubles the damage of your next hit.");
                    if (StrongHits) result += Loc.Get("YourPerkMultipliesDamageAgainstNPCs", "\nYour perk multiplies damage against NPCs by 1.5.");
                    if (Ambush) result += Loc.Get("YourPerkAdds10AgainstTargets", "\nYour perk adds 10% against targets out of combat.");
                    return result + Loc.Get("ActualDamageDependsOnTheRoll", "\nActual damage depends on the roll and attack used.");
                case Stat.critical:
                    double rolls = Math.Max(0, Math.Min(101, Math.Ceiling(2f + Value)));
                    return Loc.Get("CriticalStrikeChance", "Critical strike chance ") + N(rolls * 100 / 101) + Loc.Get("BaseRating2Modifier", "%.\nBase rating 2, modifier ") +
                        Signed(Value) + Loc.Get("DamageIsMultipliedBy15", ".\nDamage is multiplied by 1.5 and rounded down.");
                case Stat.healing:
                    float heal = ((int)(5 + .6f * Level) + Value) * (DoubleHeal ? 2 : 1);
                    return Loc.Get("HealingSpellBonus", "Healing spell bonus ") + Signed(Value) + Loc.Get("HealthUnitPeriod", " HP.") +
                        (string.IsNullOrEmpty(HealName) ? "" : Loc.Format("HealingPreview", "\n“{0}” restores {1} HP.", HealName, N(Blocked ? 0 : Halved ? heal * .5f : heal))) +
                        (DoubleHeal ? Loc.Get("IncludesThePerkThatDoublesHealing", "\nIncludes the perk that doubles healing for this spell.") : "") +
                        (Blocked ? Loc.Get("HealingIsBlocked", "\nHealing is blocked.") : Halved ? Loc.Get("HealingIsHalved", "\nHealing is halved.") : "");
                case Stat.movementSpeed:
                    return Loc.Get("RunningSpeed", "Running speed ") + N(Value) + Loc.Get("UnitsS", " units/s.") +
                        (Pathfinding ? Loc.Get("IncludesTheOutOfCombatMovement", "\nIncludes the out-of-combat movement bonus.") : "") +
                        (ForcedSpeed > 0 ? Loc.Get("AnActiveEffectSetsSpeedTo", "\nAn active effect sets speed to ") + N(ForcedSpeed) + Loc.Get("UnitsS", " units/s.") : "") +
                        Loc.Get("WalkingIsSlower", "\nWalking is slower.");
                case Stat.harvestingSpeedWoodcutting:
                    return Loc.Get("WoodcuttingTakes", "Woodcutting takes ") + N(100 - Value) + Loc.Get("OfTheUsualTime", "% of the usual time.") +
                        Loc.Get("Each10SOfWorkTakes", "\nEach 10 s of work takes ") + N(10 * (1 - Value / 100f)) + Loc.Get("SecondsPeriod", " s.");
                case Stat.DamageVsUndead:
                case Stat.DamageVsBeasts:
                case Stat.CritterSlaying:
                    string target = type == Stat.DamageVsUndead ? Loc.Get("Undead", "undead") : type == Stat.DamageVsBeasts ? Loc.Get("Beasts", "beasts") : Loc.Get("Critters", "critters");
                    return Loc.Get("DamageModifierAgainst", "Damage modifier against ") + target + " " + Signed(Value) + Loc.Get("PointsAddedBeforeTheDamageRoll", " points.\nAdded before the damage roll.");
                default: throw new ArgumentOutOfRangeException("type");
            }
        }
    }
}
