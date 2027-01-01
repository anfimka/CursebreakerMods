using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Item = ItemHandler.Item;
using Slot = ItemHandler.ItemType;
using Kind = StatsHandler.StatType;

namespace BetterItemTooltips
{
    internal static class Details
    {
        private static readonly CultureInfo DisplayCulture = Loc.Culture;
        internal static string Number(double value) { return value.ToString("0.##", DisplayCulture); }

        // BetterInventory, top to bottom in each column. Never sort Item.stats in place.
        private static readonly Kind[] Order = {
            Kind.accuracyPhysical, Kind.accuracyMagical, Kind.accuracyRanged,
            Kind.damagePhysical, Kind.damageMagical, Kind.damageRanged, Kind.critical,
            Kind.DamageVsUndead, Kind.DamageVsBeasts, Kind.CritterSlaying,
            Kind.health, Kind.healthregen, Kind.mana, Kind.manaregen, Kind.power,
            Kind.resistancePhysical, Kind.resistanceRanged, Kind.resistanceMagical,
            Kind.healing, Kind.movementSpeed, Kind.harvestingSpeedWoodcutting
        };

        internal static List<StatsHandler.Stat> Rows(Item item)
        {
            if (!item.IsEquippable() || item.stats.Count < 2) return item.stats;
            return item.stats.OrderBy(s => Array.IndexOf(Order, s.type)).ToList();
        }
        private static float Bonus(Item item, Kind kind)
        {
            float sum = 0;
            if (item != null && item.stats != null)
                foreach (var stat in item.stats)
                    if (stat.type == kind) sum += stat.value;
            return sum;
        }

        // Match PlayerEquipment.EquipItem, including the mutually exclusive hands.
        internal static float Preview(float current, Kind kind, Item item, Item equipped, Item otherHand)
        {
            if (item == equipped) return current;
            current -= Bonus(equipped, kind);
            if (item.twoHanded || (item.itemType == Slot.shield && otherHand != null && otherHand.twoHanded))
                current -= Bonus(otherHand, kind);
            return current + Bonus(item, kind);
        }

        internal static string Effect(Kind kind, float total, bool fast, bool blocked, bool halved)
        {
            switch (kind)
            {
                case Kind.healthregen:
                    if (blocked) return Loc.Get("HealthRegenerationIsTemporarilyBlocked", "Health regeneration is temporarily blocked.");
                    double tick = Math.Max(0, Math.Ceiling(total) + (fast ? 1 : 0)) * (halved ? .5 : 1);
                    double interval = fast ? 7.5 : 15;
                    return Loc.Get("RegenPrefix", "Health Regeneration ") + Number(tick / interval) + Loc.Get("RateWithTick", " units/s (") +
                        Number(tick) + Loc.Get("HPEvery", " HP every ") + Number(interval) + Loc.Get("SecondsClosing", " s)");
                case Kind.critical:
                    // The game tests a roll from 0 through 100 against a float threshold.
                    double rolls = Math.Max(0, Math.Min(101, 100 - Math.Floor(100f - (2f + total))));
                    return Loc.Get("CriticalStrikeChance", "Critical strike chance ") + Number(rolls * 100 / 101) + "%";
                case Kind.harvestingSpeedWoodcutting:
                    return Loc.Get("WoodcuttingTime", "Woodcutting time ") + Number(100 - total) + Loc.Get("OfNormal", "% of normal");
                default: return null;
            }
        }

        private static readonly Kind[] Kinds = { Kind.critical, Kind.healthregen, Kind.harvestingSpeedWoodcutting };

        internal static bool Relevant(Kind kind, Item hovered, Item equipped, Item other)
        {
            if (Bonus(hovered, kind) != 0 || Bonus(equipped, kind) != 0) return true;
            return hovered != null && other != null && (hovered.twoHanded ||
                (hovered.itemType == Slot.shield && other.twoHanded)) && Bonus(other, kind) != 0;
        }

        internal static string Append(string description, Item item, int hoveredId)
        {
            if (!item.IsEquippable() || !Input.GetKey(KeyCode.LeftShift)) return description;
            var p = Player.instance;
            if (ReferenceEquals(p, null) || ReferenceEquals(p.stats, null) ||
                ReferenceEquals(p.equipment, null)) return description;

            // Both cards show the same metrics even when the replacement loses a bonus.
            var equipped = p.equipment.GetEquippedItem(item.itemType);
            var hovered = item.typeId == hoveredId ? item : ItemHandler.instance.GetItem(hoveredId);
            var other = item.itemType == Slot.weapon ? p.equipment.GetEquippedItem(Slot.shield) :
                item.itemType == Slot.shield ? p.equipment.GetEquippedItem(Slot.weapon) : null;
            string lines = "";
            foreach (var kind in Kinds)
            {
                if (!Relevant(kind, hovered, equipped, other)) continue;
                float total = Preview(p.stats.GetStatValue(kind), kind, item, equipped, other);
                bool hp = kind == Kind.healthregen;
                if (hp && (ReferenceEquals(p.buffs, null) || ReferenceEquals(Traits.instance, null))) continue;
                lines += "\n" + Effect(kind, total, hp && Traits.instance.HasTrait(Traits.Innateregen11),
                    hp && (p.buffs.HasBuff(90) || p.buffs.HasBuff(92)), hp && p.buffs.HasBuff(114));
            }
            if (lines.Length == 0) return description;
            return description + (string.IsNullOrEmpty(description) ? "" : "\n\n") +
                Loc.Get("ComparisonHeader", "<color=yellow>With this item</color>") + lines;
        }
    }
}
