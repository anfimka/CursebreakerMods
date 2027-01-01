using System;
using System.Reflection;
using Ability = AbilityHandler.Ability;
using Stat = StatsHandler.StatType;
using Skill = SkillsHandler.SkillType;

namespace BetterTraitTooltips
{
    internal sealed partial class Sheet
    {
        private void Tier(int id, Player p)
        {
            Row(Loc.Get("SkillXPGained", "Skill XP gained"), "+5%");
            bool higher = id >= 42;
            switch (id)
            {
                case 30: case 42:
                    Bonus(Stat.movementSpeed, higher ? 1 : .5f, Loc.Get("OutOfCombat", " (out of combat)"));
                    Note = higher ? Loc.Get("TheNewPathfinderBonusReplacesThe", "The new Pathfinder bonus replaces the old one.") : Loc.Get("PathfinderIncreasesSpeedOutOfCombat", "Pathfinder increases speed out of combat.");
                    break;
                case 32: case 44: case 34: case 46:
                    Row(Loc.Get("AttackInterval", "Attack interval"), "−10%");
                    Note = (id == 34 || id == 46 ? Loc.Get("ForBowAttacks", "For bow attacks.") : Loc.Get("ForBladesBattleaxesAndHammers", "For blades, battleaxes and hammers.")) +
                        Loc.Get("BothTiersTogetherReduceTheBase", " Both tiers together reduce the base attack interval by 20%.");
                    break;
                case 35: case 47:
                    Bonus(Stat.mana, higher ? 10 : 5);
                    if (higher) Row(StatName(Stat.manaregen), Rate(.8f / 5f), "StatIcons/manaregen");
                    break;
                case 36: case 48:
                    Bonus(Stat.health, 5);
                    if (higher) HealthRate(p, false);
                    break;
                case 37: case 38: case 39: case 49: case 50: case 51:
                    Chance(higher ? 7 : 5, Loc.Get("ExceptionalQualityChance", "Exceptional quality chance"));
                    Note = Loc.Get("EligibleEquipmentOnlyExceptionalItemsHave", "Eligible equipment only. Exceptional items have 25% larger stat bonuses and 25% smaller penalties. Values are rounded to whole numbers. ") +
                        Loc.Get("ItemValueRisesBy25Only", "Item value rises by 25%. Only the highest tier applies.");
                    break;
                case 40: case 52:
                    Row(Loc.Get("PotionEffectDuration", "Potion effect duration"), higher ? "+20%" : "+10%");
                    Note = Loc.Get("BothTiersTogetherAdd30To", "Both tiers together add 30% to base duration.");
                    break;
            }
        }

        internal void Spell(Player p, Ability a)
        {
            if (a == null) return;
            Dynamic = true;
            // Match UI_AbilityTooltips and the rows inserted by BetterAbilityTooltips.
            if (a.manaRequirement > 0) Row(Loc.Get("ManaCost", "Mana cost"), a.manaRequirement.ToString(), "Common/Mana");
            Cooldown(a.cooldown);
            Seconds(Loc.Get("CastTime", "Cast time"), a.attackTime);
            if (!ReferenceEquals(p, null))
            {
                abilityRows.Read(p, a);
                AddRange(abilityRows);
            }
            if (a.attackDistance > 0) Row(Loc.Get("Range", "Range"), Number(a.attackDistance) + Loc.Get("MetresSuffix", " m"));
            int id = a.abilityId;
            if (id == 152) Note = Preview.MeditationNote(p);
            else if (id == 150 || id == 151)
            {
                Note = Loc.Get("StartsAt1AndIncreasesBy", "Starts at +1 and increases by 1 every 10 Sorcery levels.");
                if (!ReferenceEquals(p, null))
                {
                    int step = p.levels.GetSkill(Skill.magic).GetLevel() / 10 + 1;
                    if (step <= 10) Note += Loc.Format("NextBonus", " At level {0} the bonus reaches {1}.", step * 10, "+" + (step + 1));
                }
            }
            else if (id == 277)
                Note = Loc.Get("EachBarConsumesTheMaterialsIn", "Each bar consumes the materials in the smelter recipe. Base XP is 10 + 0.15 × ore level squared, rounded down, then multiplied by the material level multiplier.");
            else if (id == 275 || id == 276 || id == 278) return;
            else
            {
                bool ranged = id == 130 || (id >= 254 && id <= 257) || id == 352;
                string skill = ranged ? Loc.Get("Archery", "Archery") : id == 259 ? Loc.Get("Defence", "Defence") : Loc.Get("Attack", "Attack");
                Note = Loc.Get("EquipmentDamageGains1Plus1", "Equipment damage gains 1 plus 1 for every 2 levels of ") + skill + ".";
                if (ranged) Note += Loc.Get("DistanceMultiplier", " Distance increases base damage up to ×1.5.");
                switch (id)
                {
                    case 130: case 132: Note += Loc.Get("Multiplier125", " Attack multiplier ×1.25."); break;
                    case 141: Note += Loc.Get("BleedingDeals50OfBaseDamage", " Bleeding deals 50% of base damage per tick."); break;
                    case 244: Note += Loc.Get("TheSecondHitFollowsAfter0", " The second hit follows after 0.5 s."); break;
                    case 255: Note += Loc.Get("Multiplier150", " Attack multiplier ×1.5 with no random variation."); break;
                    case 258: case 259: Note += Loc.Get("Multiplier200", " Attack multiplier ×2."); break;
                    case 352:
                        Note += Loc.Get("Multiplier50", " Attack multiplier ×0.5.");
                        Description = Loc.Get("UnlocksThrowBlightpowderAHitReduces", "Unlocks Throw Blightpowder. A hit reduces healing received by the target.");
                        break;
                }
            }
        }

        // Same input IDs as UseItemOnItem. Resolve the resource level without running RefineAbility.
        private static readonly MethodInfo RefineLevel =
            typeof(UnitAttacks).GetMethod("GetRefineXpLevel", BindingFlags.NonPublic | BindingFlags.Instance);

        private bool Refine(int id, Player p)
        {
            int input;
            Skill skill = Skill.fishing;
            switch (id)
            {
                case 198: input = 33; skill = Skill.mining; break;
                case 223: input = 34; skill = Skill.mining; break;
                case 199: input = 105; break;
                case 200: input = 186; break;
                case 224: input = 187; break;
                case 225: input = 188; break;
                case 276: input = 189; break;
                case 203: input = 61; skill = Skill.woodcutting; break;
                case 221: input = 62; skill = Skill.woodcutting; break;
                case 222: input = 977; skill = Skill.woodcutting; break;
                default:
                    if (id < 226 || id > 234) return false;
                    int tier = (id - 226) / 3;
                    switch ((id - 226) % 3)
                    {
                        case 0: input = 2000 + tier; skill = Skill.mining; break;
                        case 1: input = 2009 + tier; skill = Skill.woodcutting; break;
                        default: input = 2003 + tier; break;
                    }
                    break;
            }
            Row(Loc.Get("MaterialProduct", "Material → product"), "1 → 1");
            if (ReferenceEquals(p, null) || ReferenceEquals(p.attacks, null) || ReferenceEquals(HarvestablesHandler.instance, null) ||
                ReferenceEquals(ItemHandler.instance, null) || RefineLevel == null) return true;
            int level = id == 203 ? 1 : (int)RefineLevel.Invoke(p.attacks, new object[] {input, skill});
            float xp = HarvestablesHandler.instance.GetHarvestingXp(skill, level);
            if (id != 203) xp *= SkillsHandler.GetSkillingXpRateMultiplier(skill, level);
            if (skill == Skill.mining) xp *= 1.5f;
            Row(Loc.Get("XPBeforeBonuses", "XP before bonuses"), Number(xp));
            Note = Loc.Get("PerOperationMaterialLevel", "Per operation. Material level ") + level + ".";
            if (skill == Skill.fishing) Note += Loc.Get("IncludesTripleFishingXP", " Includes triple Fishing XP.");
            if (skill == Skill.mining) Note += Loc.Get("IncludesThe15OreGathering", " Includes the ×1.5 ore gathering multiplier.");
            Dynamic = true;
            if (!ReferenceEquals(p.buffs, null) && !ReferenceEquals(Traits.instance, null))
            {
                if (p.buffs.HasBuff(14)) xp *= 1 + p.buffs.GetBuffAmount(14);
                if (Traits.instance.HasSkillTrait(skill)) xp *= 1.1f;
                if (Traits.instance.HasTrainerTrait(skill, 1)) xp *= 1.05f;
                if (Traits.instance.HasTrainerTrait(skill, 2)) xp *= 1.05f;
                Row(Loc.Get("XPWithBonuses", "XP with bonuses"), Number(xp));
            }
            return true;
        }
    }
}
