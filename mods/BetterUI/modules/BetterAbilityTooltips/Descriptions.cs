using Ability = AbilityHandler.Ability;

namespace BetterAbilityTooltips
{
    // Substitute text only inside the ability tooltip. Keep the shared ability and lore intact.
    public static class Descriptions
    {
        public static string For(Ability ability)
        {
            string text;
            switch (ability.abilityId)
            {
                case 30:
                    text = Loc.Get("AbilityBlocksOneHitTheSoonerYou", "Blocks one hit. The sooner you are hit after raising your shield, the more damage it absorbs. Requires a shield.");
                    break;
                case 41:
                    text = Loc.Get("AbilityDealsMagicDamageOnImpactThe", "Deals magic damage on impact. The target then loses mana every second.");
                    break;
                case 65:
                    text = Loc.Get("AbilityConvertsHalfYourCurrentHealthInto", "Converts half your current health into an equal amount of mana.");
                    break;
                case 85:
                    text = Loc.Get("AbilityPreventsOneStunRootSlowOr", "Prevents one stun, root, slow or knockback.");
                    break;
                case 103:
                    text = Loc.Get("AbilityTeleportsYouHomeOrToAn", "Teleports you home or to an available nearby destination. Cannot be used in combat.");
                    if (Traits.instance != null && Traits.instance.HasTrait(1201) &&
                        (UI_Inventory.instance == null || !UI_Inventory.instance.HasItem(1019)))
                        text += Loc.Get("AbilityTheShorterCooldownAppliesOnlyTo", " The shorter cooldown applies only to the destination specified by the perk.");
                    break;
                case 139: text = Loc.Get("AbilityStrikesNearbyEnemiesWithLightning", "Strikes nearby enemies with lightning."); break;
                case 142: text = Loc.Get("AbilityRootsDealMagicDamageAndPrevent", "Roots deal magic damage and prevent the target from moving."); break;
                case 218: text = Loc.Get("AbilityStunsTheTargetAndBrieflyLowers", "Stuns the target and briefly lowers all its defences."); break;
                case 236: text = Loc.Get("AbilityAStrikeFromBehindDealsFixed", "A strike from behind deals fixed damage. Other angles use the normal damage range."); break;
                case 244: text = Loc.Get("AbilityHitsTheAreaAroundTheTarget", "Hits the area around the target twice, half a second apart."); break;
                case 250: text = Loc.Get("AbilityHitsEnemiesAroundTheTargetEach", "Hits enemies around the target. Each shot adds a soul shard. Shots three and five hurt you. The third also lowers your melee protection, the fifth roots you, and the eighth knocks you back and roots you."); break;
                case 292: case 336:
                    text = Loc.Get("AbilityRainsIceProjectilesOnEnemiesEach", "Rains ice projectiles on enemies. Each deals area magic damage and roots enemies.");
                    break;
                case 293: text = Loc.Get("AbilityDealsMagicDamageAndSlowsThe", "Deals magic damage and slows the target."); break;
                case 338: text = Loc.Get("AbilityCreatesAStationaryBlizzardAtThe", "Creates a stationary blizzard at the cast location. It periodically damages and slows enemies."); break;
                case 340: text = Loc.Get("AbilityThrowsASnowballThatDealsMinor", "Throws a snowball that deals minor magic damage."); break;
                case 352: text = Loc.Get("AbilityThrowsPowderThatDamagesTheTarget", "Throws powder that damages the target and halves healing received."); break;
                default:
                    int output = Product(ability.abilityId);
                    if (output == 0 || ItemHandler.instance == null) return ability.description;
                    var item = ItemHandler.instance.GetItem(output);
                    if (item == null || string.IsNullOrEmpty(item.itemName)) return ability.description;
                    text = Loc.Get("AbilityProcessesOneUnitOfRawMaterial", "Processes one unit of raw material per cast. Produces ") + item.itemName + ".";
                    break;
            }
            return "<color=green>" + text + "</color>";
        }

        // UnitAttacks.RefineAbility and the separate spruce branch.
        internal static int Product(int id)
        {
            switch (id)
            {
                case 144: return 930;
                case 145: return 936;
                case 146: return 935;
                case 147: case 260: case 261: return 943;
                case 262: return 1232;
                case 263: case 264: case 279: return 1243;
                case 265: case 268: case 271: return 9079;
                case 266: case 269: case 272: return 9078;
                case 267: case 270: case 273: return 9077;
                default: return 0;
            }
        }
    }
}
