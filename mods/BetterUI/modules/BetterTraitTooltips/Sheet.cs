using System;
using System.Collections.Generic;
using System.Globalization;
using Stat = StatsHandler.StatType;

namespace BetterTraitTooltips
{
    internal sealed partial class Sheet : List<Line>
    {
        private readonly Preview abilityRows = new Preview();
        internal string Note, Description;
        internal bool Dynamic;
        internal int TraitId;
        private const string Star = "Common/bonusStar";
        private static string Number(float n) { return n.ToString("0.##", Loc.Culture); }
        private void Row(string label, string value, string icon = Star) { Add(new Line(icon, label, value)); }
        private void Bonus(Stat stat, float n, string condition = "")
        {
            Row(StatName(stat) + condition, (n > 0 ? "+" : "") + Number(n), "StatIcons/" + stat.ToString().ToLowerInvariant());
        }
        private void Seconds(string label, float seconds)
        {
            if (seconds > 0) Row(label, Duration.Format(seconds), "Common/Hourglass");
        }
        private void Cooldown(float seconds)
        {
            if (seconds > 0) Row(Loc.Get("Cooldown", "Cooldown"), Duration.Format(seconds), "Common/Cooldown");
        }

        // Both random helpers use integer Range(0, 101). A strict > 95 passes on 96..100.
        private void Chance(int outcomes, string label = null)
        {
            Row(label ?? Loc.Get("ProcChance", "Proc chance"), Number(outcomes * 100f / 101) + "%");
        }

        internal bool Same(Sheet other)
        {
            if (Count != other.Count || Note != other.Note || Description != other.Description) return false;
            for (int i = 0; i < Count; i++)
                if (this[i].Label != other[i].Label || this[i].Value != other[i].Value || this[i].Icon != other[i].Icon) return false;
            return true;
        }

        internal void Read(int id, Traits.Trait trait, Player p)
        {
            Clear();
            TraitId = id;
            Note = Description = null;
            Dynamic = false;
            if (trait.learnAbility > 0)
            {
                if (!ReferenceEquals(AbilityHandler.instance, null)) Spell(p, AbilityHandler.instance.GetAbility(trait.learnAbility));
                return;
            }
            if (id >= 30 && id <= 53) { Tier(id, p); return; }
            if (id >= 12 && id <= 23)
            {
                Row(Loc.Get("StartingXP", "Starting XP"), "+300");
                Row(Loc.Get("SkillXPGained", "Skill XP gained"), "+10%");
                Note = Loc.Get("AlsoAppliesToTheStarting300", "Also applies to the starting 300 XP.");
                return;
            }
            if (id >= 157 && id <= 172)
            {
                bool higher = id >= 165;
                Chance(5);
                if ((id - 157) % 8 < 3)
                {
                    Row(Loc.Get("ExtraGatheringAttempts", "Extra gathering attempts"), higher ? "+2" : "+1");
                    Note = Loc.Get("EachAttemptRollsForResourcesAgain", "Each attempt rolls for resources again. Drops are not guaranteed.");
                }
                else
                {
                    Row(Loc.Get("XPOnSuccess", "XP on success"), higher ? "+50%" : "+25%");
                    Note = Loc.Get("OnlyForRecipesWithoutAFixed", "Only for recipes without a fixed XP reward.");
                }
                if (higher) Note += Loc.Get("ReplacesFirstTier", " Replaces the first tier bonus.");
                return;
            }
            if (id >= 176 && id <= 184)
            {
                Chance(25);
                if (id == 176 || id == 179) { Speed(1, 5); return; }
                if (id == 182) { Bonus(Stat.mana, 5); return; }
                if (id == 177 || id == 180 || id == 183) { Heal(p, 5); return; }
                if (id == 178) Bonus(Stat.damagePhysical, 1);
                if (id == 181) Bonus(Stat.damageRanged, 1);
                if (id == 184) Bonus(Stat.damageMagical, 1);
                Seconds(Loc.Get("Duration", "Effect duration"), 20);
                return;
            }
            if (Refine(id, p)) return;
            switch (id)
            {
                case 3: Bonus(Stat.critical, 15); Note = Loc.Get("Adds15ChancesIn101About", "Adds 15 chances in 101, about 14.85 percentage points."); break;
                case 4: Row(Loc.Get("HealthLost", "Health lost"), "1"); Seconds(Loc.Get("Interval", "Interval"), 60); break;
                case 9: Row(StatName(Stat.healing), "100%"); Cooldown(3600); break;
                case 11:
                    Row(Loc.Get("HealthCap", "Health cap"), "50%"); HealthRate(p, true);
                    Description = Loc.Get("TakingThisTraitCostsHalfYour", "Taking this trait costs half your current health. Health regenerates twice as often.");
                    break;
                case 24:
                    Row(Loc.Get("DamageToEnemies", "Damage to enemies"), "+50%"); Row(Loc.Get("DamageTaken", "Damage taken"), "+50%");
                    break;
                case 27: Chance(25); Bonus(Stat.power, 15); break;
                case 103: case 194:
                    int defence = id == 103 ? 3 : 4;
                    Bonus(Stat.resistancePhysical, defence);
                    Bonus(Stat.resistanceRanged, defence);
                    Bonus(Stat.resistanceMagical, defence);
                    break;
                case 173: Bonus(Stat.resistanceMagical, 10); break;
                case 174: Bonus(Stat.resistanceRanged, 10); break;
                case 175: Bonus(Stat.resistancePhysical, 10); break;
                case 185: case 282: Bonus(Stat.damagePhysical, id == 185 ? 1 : 5); break;
                case 187: case 284: Bonus(Stat.damageRanged, id == 187 ? 1 : 5); break;
                case 189: case 285: Bonus(Stat.damageMagical, id == 189 ? 1 : 5); break;
                case 186: case 265: Bonus(Stat.accuracyPhysical, id == 186 ? 10 : 50); break;
                case 188: case 267: case 270: Bonus(Stat.accuracyRanged, id == 188 ? 10 : id == 267 ? 50 : 40); break;
                case 190: case 266: case 271: Bonus(Stat.accuracyMagical, id == 190 ? 10 : id == 266 ? 50 : 40); break;
                case 191: Chance(20); DamageBuff(4); break;
                case 192: Chance(20); PercentHeal(p, 10); break;
                case 193:
                    Chance(20); Row(Loc.Get("DamageReflected", "Damage reflected"), "10%"); Row(Loc.Get("Minimum", "Minimum"), "1");
                    Note = Loc.Get("BasedOnTheOriginalDamageRounded", "Based on the original damage, rounded down. Pure damage is not reflected."); break;
                case 201: Row(Loc.Get("FishingXP", "Fishing XP"), "+20%"); Note = Loc.Get("BasedOnXPForCookingFish", "Based on XP for cooking fish before the Cooking bonus."); break;
                case 202: Row(Loc.Get("CookingXP", "Cooking XP"), "+20%"); break;
                case 204: case 205:
                    Row(id == 204 ? Loc.Get("ExtraAcorns", "Extra acorns") : Loc.Get("Firewood", "Firewood"), Loc.Get("OneItem", "1 item"));
                    Row(Loc.Get("BaseChance", "Base chance"), Loc.Get("OneInFifteen", "1 in 15"));
                    if (id == 204) Description = Loc.Get("ChoppingSpruceAndOakGivesAn", "Chopping spruce and oak gives an extra chance to find an acorn.");
                    Note = Loc.Get("ChanceDependsOnSkillLevelTool", "Chance depends on skill level, tool, stars and previous failures."); break;
                case 206: case 207: Chance(50, Loc.Get("ChanceToFindAHerb", "Chance to find a herb")); Row(Loc.Get("Amount", "Amount"), Loc.Get("OneItem", "1 item"));
                    Note = Loc.Get("RolledSeparatelyEachTimeYouReceive", "Rolled separately each time you receive loot."); break;
                case 211: case 212: Chance(id == 211 ? 25 : 60, Loc.Get("ChancePerFishingSpot", "Chance per fishing spot")); Row(Loc.Get("SearchRadius", "Search radius"), Loc.Get("SearchDistance", "15 m"));
                    Note = Loc.Get("OneRollPerFishingSpotIn", "One roll per fishing spot in range. Each success gives one worm."); break;
                case 213: Chance(10); Row(Loc.Get("Worms", "Worms"), Loc.Get("OneItem", "1 item")); Note = Loc.Get("AnExtraRollWhenDiggingRegardless", "An extra roll when digging, regardless of distance to water."); break;
                case 214: Row(Loc.Get("CottonUsed", "Cotton used"), Loc.Get("ThreeItems", "3 items")); Row(Loc.Get("Output", "Output"), Loc.Get("OneItem", "1 item")); break;
                case 237: PercentHeal(p, 15); Cooldown(15); Description = Loc.Get("EquippingAShieldRestoresHealth", "Equipping a shield restores health."); break;
                case 238: DamageBuff(15); Cooldown(15); Description = Loc.Get("EquippingAShieldTemporarilyIncreasesYour", "Equipping a shield temporarily increases your damage."); break;
                case 239: case 240:
                    Row(Loc.Get("LifeSteal", "Life steal"), id == 239 ? "25%" : "100%");
                    Note = Loc.Get("BasedOnActualDamageDealtCapped", "Based on actual damage dealt, capped by the target's remaining health. Healing blocks and penalties apply.");
                    break;
                case 241: case 242:
                    Dynamic = true;
                    if (!ReferenceEquals(p, null) && !ReferenceEquals(AbilityHandler.instance, null))
                    {
                        var spell = AbilityHandler.instance.GetAbility(id == 241 ? 10 : 68);
                        if (spell != null) Row(StatName(Stat.damageMagical), new Damage().Read(p, spell, true), "StatIcons/damagemagical");
                    }
                    Row(Loc.Get("Radius", "Radius"), Loc.Get("ShieldDistance", "3 m"));
                    Note = Loc.Get("BaseSpellDamage1252", "Base spell damage × 1.25 + 2. Rolls from 70% to 100%. Base damage rises by 1 every 2 Sorcery levels."); break;
                case 243: case 244: Row(Loc.Get("AttackInterval", "Attack interval"), "−10%"); Note = Loc.Get("AppliesToNormalWeaponAttacks", "Applies to normal weapon attacks."); break;
                case 245: case 246:
                    Chance(20, Loc.Get("PoisonChance", "Poison chance"));
                    Poison(p, id == 245 ? 45 : 6);
                    Seconds(Loc.Get("Interval", "Interval"), 2); Seconds(Loc.Get("Duration", "Effect duration"), 30);
                    Note = Loc.Get("PoisonAttackRule", "30% of base attack damage, rounded down. Only for normal attacks without active poison."); break;
                case 247: case 263: Row(Loc.Get("ManaFromPotion", "Mana from potion"), "+50%"); break;
                case 248: Row(Loc.Get("HealingFromMana", "Healing from mana"), "50%"); Note = Loc.Get("HalfThePotionSStrengthIncluding", "Half the potion's strength, including the mana potion boost, before the satiety bonus."); break;
                case 249: case 250: Speed(2, 3); Cooldown(15); break;
                case 251: Speed(2, 3); DamageBuff(15); break;
                case 252: PercentHeal(p, 20); break;
                case 254: case 255:
                    Row(Loc.Get("LowMaterial", "Level 1 material"), Number(19.81f) + "%"); Row(Loc.Get("HighMaterial", "Level 100 material"), "1%");
                    Note = Loc.Get("RolledPerUnitOfMaterialStarts", "Rolled per unit of material. Starts at 20% and loses 0.19 percentage points per material level."); break;
                case 256: case 257:
                    Chance(15); Dynamic = true;
                    if (!ReferenceEquals(p, null)) Bonus(Stat.mana, (int)(p.stats.GetStatValue(Stat.mana) * .2f));
                    Note = Loc.Get("ManaRefundRule", "20% of maximum mana, rounded down. Clothing and headwear roll separately."); break;
                case 259: case 268:
                    Row(Loc.Get("SatietyDuration", "Satiety duration"), "+33%");
                    if (id == 268) Description = Loc.Get("FishDishesKeepYouFullLonger", "Fish dishes keep you full longer.");
                    Note = Loc.Get("TheIncreaseIsRoundedDownThe", "The increase is rounded down. The fish bonus applies after the general food bonus."); break;
                case 260: case 269: Row(Loc.Get("HealthPerTick", "Health per tick"), "+1"); break;
                case 261: Row(Loc.Get("PotionDuration", "Potion duration"), "+25%"); break;
                case 262: Row(Loc.Get("HealingFromPotion", "Healing from potion"), "+50%"); break;
                case 264: Row(Loc.Get("OpeningDamage", "Opening damage"), "+10%"); Description = Loc.Get("YouDealMoreDamageToEnemies", "You deal more damage to enemies that have yet to enter combat."); break;
                case 272: case 273:
                    Row(id == 272 ? Loc.Get("BaseRoutes", "Base routes") : Loc.Get("ExtraRoutes", "Extra routes"), "5");
                    Note = Loc.Get("SpruceUpTo400MWillow", "Spruce up to 400 m, willow up to 700 m, oak and winter pine up to 1100 m. Cypress, yew and birch have no range limit. Some routes require quests."); break;
                case 274: case 275: Row(Loc.Get("ResourceLevel", "Resource level"), "30"); Row(Loc.Get("ResourceSupply", "Resource supply"), "10–19"); Seconds(Loc.Get("GatheringTime", "Gathering time"), id == 274 ? 1.5f : 3); Seconds(Loc.Get("Recovery", "Recovery"), 900); break;
                case 280: case 281: case 283: case 287: case 288: case 289: case 290: case 291:
                    Row(Loc.Get("FurnitureOnLearning", "Furniture on learning"), id == 287 ? Loc.Get("TwoItems", "2 items") : Loc.Get("OneItem", "1 item")); break;
                case 286: Bonus(Stat.health, 50); break;
                case 293:
                    Dynamic = true; Row(Loc.Get("HealingMultiplier", "Healing multiplier"), "×2");
                    if (!ReferenceEquals(p, null)) Bonus(Stat.healing, Preview.Heal(p, 12, true));
                    Note = Loc.Get("HealingFormula", "5 + 60% of Sorcery level, rounded down. The healing bonus is added before doubling."); break;
                case 1201:
                    Cooldown(2); Description = Loc.Get("OnlySpeedsUpHomecomingForOne", "Only speeds up Homecoming for one destination."); break;
            }
        }

        private void Poison(Player p, int attack)
        {
            Dynamic = true;
            var a = ReferenceEquals(AbilityHandler.instance, null) ? null : AbilityHandler.instance.GetAbility(attack);
            if (ReferenceEquals(p, null) || a == null)
            {
                Row(Loc.Get("DamagePerTick", "Damage per tick"), "30%");
                return;
            }
            var damage = new Damage();
            damage.Read(p, a);
            int min = (int)(damage.Low * .3f), max = (int)(damage.High * .3f);
            Row(Loc.Get("PoisonDamagePerTick", "Poison damage per tick"), min == max ? min.ToString() : min + "–" + max);
        }

        private void Speed(int n, int seconds)
        {
            Bonus(Stat.movementSpeed, n);
            Seconds(Loc.Get("SpeedBoost", "Speed boost"), seconds);
        }

        private void DamageBuff(int seconds)
        {
            Bonus(Stat.damagePhysical, 2);
            Bonus(Stat.damageRanged, 2);
            Bonus(Stat.damageMagical, 2);
            Seconds(Loc.Get("DamageBoost", "Damage boost"), seconds);
        }

        private void Heal(Player p, float amount)
        {
            Dynamic = true;
            if (!ReferenceEquals(p, null) && !ReferenceEquals(p.buffs, null))
            {
                if (p.buffs.HasBuff(92)) amount = 0;
                else if (p.buffs.HasBuff(114)) amount *= .5f;
            }
            Bonus(Stat.healing, amount);
        }

        private void PercentHeal(Player p, int percent)
        {
            Dynamic = true;
            int min = percent == 10 ? 0 : 1;
            if (!ReferenceEquals(p, null)) Heal(p, Math.Max(min, (int)(p.stats.GetStatValue(Stat.health) * (percent / 100f))));
            Note = percent + Loc.Get("OfMaximumHealthRoundedDown", "% of maximum health, rounded down.") + (min == 1 ? Loc.Get("Minimum1BeforeHealingPenalties", " Minimum 1 before healing penalties.") : "");
        }
    }
}
