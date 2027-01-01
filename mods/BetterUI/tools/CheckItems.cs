using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Xml;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Item = ItemHandler.Item;
using Slot = ItemHandler.ItemType;
using Details = BetterItemTooltips.Details;
using Items = BetterItemTooltips.Plugin;
using Sheet = BetterTraitTooltips.Sheet;
using Stat = StatsHandler.Stat;
using Kind = StatsHandler.StatType;

static class CheckItems
{
    static void Check(bool ok, string detail)
    {
        if (!ok) throw new Exception("Item tooltip: " + detail);
    }

    static void Rate(float value, string expected)
    {
        var stat = new Stat { type = Kind.manaregen, value = value };
        var text = (value > 0 ? "+" : "") + Items.ItemValue(stat, new Item { itemType = Slot.armor });
        Check(text == expected && text + CheckText.Pick(" units/s", " ед./с") == Sheet.Rate(value / 5f), expected);
        Check(stat.value == value && stat.type == Kind.manaregen, "stat mutated");
    }

    static float Quality(List<CodeInstruction> code, float factor, float value)
    {
        var field = typeof(Stat).GetField("value");
        int site = Enumerable.Range(1, code.Count - 3).FirstOrDefault(i =>
            code[i-1].opcode == OpCodes.Ldfld && Equals(code[i-1].operand, field) &&
            code[i].opcode == OpCodes.Ldc_R4 && Equals(code[i].operand, factor));
        Check(site > 0 && code[site+1].opcode == OpCodes.Mul &&
            code[site+2].Calls(typeof(UnityEngine.Mathf).GetMethod("RoundToInt")), "quality multiplier");
        return (float)Math.Round(value * (float)code[site].operand);
    }

    // Inspect XML without loading Unity. Percentage attributes are weights, never
    // displayed percentages. Only reproduce selected LoadItems examples below.
    static void CheckData(string managed)
    {
        int count = 0, attributes = 0, generated = 0, boosts = 0;
        var unknown = new List<string>();
        var duplicate = new List<string>();
        var kinds = new HashSet<Kind>();
        foreach (var file in Directory.GetFiles(Path.Combine(managed, "..", "Data", "XMLs", "Items"), "Items*.xml"))
        {
            var xml = new XmlDocument { XmlResolver = null };
            xml.Load(file);
            foreach (XmlElement node in xml.SelectNodes("//item[@slot]"))
            {
                var item = new Item { itemType = (Slot)Enum.Parse(typeof(Slot), node.GetAttribute("slot"), true) };
                if (!item.IsEquippable()) continue;
                count++;
                string id = node.GetAttribute("id");
                if (node.SelectSingleNode("generate/@generatestats") != null) generated++;
                boosts += node.SelectNodes("xpboost").Count;
                var seen = new HashSet<Kind>();
                foreach (XmlAttribute a in node.SelectNodes("stat/@*"))
                {
                    attributes++;
                    Kind kind;
                    if (!Enum.TryParse(a.Name, true, out kind)) { unknown.Add(id + "/" + a.Name); continue; }
                    if (!seen.Add(kind)) duplicate.Add(id + "/" + kind);
                    kinds.Add(kind);
                    float value = float.Parse(a.Value.TrimEnd(new[] { '%' }), CultureInfo.InvariantCulture);
                    if (a.Value.EndsWith("%"))
                    {
                        if (id != "337" && id != "725" && id != "636") continue;
                        float weight = int.Parse(node.GetAttribute("level")) * (value / 100f) * .8f;
                        if (kind == Kind.mana) value = weight * 1.2f * 3;
                        else if (kind == Kind.healthregen) value = weight * .05f * 3;
                        else if (kind == Kind.resistancePhysical) value = weight * .7f * 3;
                        else continue;
                    }
                    var text = Items.ItemValue(new Stat { type = kind, value = value }, item);
                    if (id == "337" && kind == Kind.mana) Check(text == CheckText.Pick("3.46", "3,46"), "fractional mana");
                    if (id == "725" && kind == Kind.healthregen) Check(text == CheckText.Pick("0.6", "0,6"), "regen points");
                    if (id == "636" && kind == Kind.resistancePhysical) Check(text == CheckText.Pick("-100.8", "-100,8"), "protection");
                    Check(!text.Contains(CheckText.Pick(",", ".")) && !text.Contains("%"), "raw equipment formatting " + id);
                }
            }
        }
        Check(count > 0 && kinds.Count == 20 && generated > 0, "XML coverage");
        Console.WriteLine("Gear XML: {0} entries, {1} with stat templates, {2} stat attributes, {3} XP boosts",
            count, generated, attributes, boosts);
        Console.WriteLine("Ignored by game: " + string.Join(", ", unknown));
        Console.WriteLine("Overwritten by game: " + string.Join(", ", duplicate));
    }

    public static void Run(string managed)
    {
        CheckData(managed);
        var load = PatchProcessor.GetOriginalInstructions(AccessTools.DeclaredMethod(typeof(ItemHandler), "LoadItems"));
        var names = PatchProcessor.GetOriginalInstructions(AccessTools.DeclaredMethod(typeof(StatsHandler), "GetStatName"));
        Check(names.Any(c => Equals(c.operand, "Mana Restoration")), "localization key");
        // ID 335, wool-wizardrobe. LoadItems rounds quality before display.
        float robe = (int)(2f + 8 * .4f);
        Rate(robe, "+1");
        Rate(Quality(load, 1.25f, robe), CheckText.Pick("+1.2", "+1,2"));
        Rate(-robe, "-1");
        Rate(Quality(load, .75f, -robe), CheckText.Pick("-0.8", "-0,8"));
        Rate(.8f, CheckText.Pick("+0.16", "+0,16"));
        Rate(-.8f, CheckText.Pick("-0.16", "-0,16"));
        Rate(1.234f, CheckText.Pick("+0.25", "+0,25"));
        Rate(0, "0");
        VerifyValues();
        VerifySwap();
        Check(Sheet.StatName(Kind.manaregen) == CheckText.Pick("Mana Restoration", "Восстановление маны"), "name");
        Check(typeof(Items).Assembly.GetReferencedAssemblies().All(a =>
            !a.Name.StartsWith("Better") && a.Name != "WiderTooltips" && a.Name != "CursebreakerRu"), "dependency");
        Verify(0, false);
        Verify(50, true);
        Verify(50, false);
        Console.WriteLine("Checked 21 gear stats, order, quality, Shift, hand swaps and comparison with both WiderTooltips orders");
    }

    static Item Gear(Slot slot, float bonus, bool twoHanded)
    {
        return new Item { itemType = slot, twoHanded = twoHanded,
            stats = new List<Stat> { new Stat { type = Kind.critical, value = bonus } } };
    }

    static void VerifySwap()
    {
        var weapon = Gear(Slot.weapon, 2, false);
        var shield = Gear(Slot.shield, 3, false);
        var big = Gear(Slot.weapon, 7, true);
        Check(Details.Preview(6, Kind.critical, big, weapon, shield) == 8, "remove both hands");
        Check(Details.Preview(8, Kind.critical, shield, null, big) == 4, "remove two-handed");
        Check(Details.Preview(6, Kind.critical, shield, shield, weapon) == 6, "equipped");
        Check(Details.Preview(6, Kind.critical, Gear(Slot.weapon, 1, false), weapon, shield) == 5, "keep shield");
        var empty = Gear(Slot.weapon, 0, false);
        Check(Details.Relevant(Kind.critical, empty, weapon, shield), "lost bonus");
        Check(!Details.Relevant(Kind.critical, empty, null, shield), "unchanged shield");
        empty.twoHanded = true;
        Check(Details.Relevant(Kind.critical, empty, null, shield), "lost shield");
        var cells = BetterInventory.Layout.Cells;
        var order = cells.OrderBy(x => x.Value.X).ThenBy(x => x.Value.Y).Select(x => x.Key).ToList();
        weapon.stats = order.AsEnumerable().Reverse().Select(k => new Stat { type = k }).ToList();
        Check(Details.Rows(weapon).Select(s => s.type).SequenceEqual(order), "inventory order");
        Check(weapon.stats[0].type == order.Last(), "original order changed");
        weapon.itemType = Slot.resource;
        Check(Details.Rows(weapon) == weapon.stats, "resource changed");
        var inventory = new BetterInventory.Details { Value = 4 };
        Check(inventory.Describe(Kind.critical).StartsWith(Details.Effect(Kind.critical, 4, false, false, false)), "inventory critical");
    }
    static void VerifyValues()
    {
        var gear = new Item { itemType = Slot.head };
        var stat = new Stat();
        foreach (Kind kind in Enum.GetValues(typeof(Kind)))
        {
            if (kind == Kind.none || kind == Kind.manaregen) continue;
            stat.type = kind;
            stat.value = 2.25f;
            Check(Items.ItemValue(stat, gear) == CheckText.Pick("2.25", "2,25"), kind + " bonus");
            stat.value = -2.25f;
            Check(Items.ItemValue(stat, gear) == CheckText.Pick("-2.25", "-2,25"), kind + " penalty");
        }
        stat.type = Kind.movementSpeed;
        stat.value = .25f;
        Check(Items.ItemValue(stat, gear) == CheckText.Pick("0.25", "0,25"), "9328");
        gear.itemType = Slot.consumable;
        Check(Items.ItemValue(stat, gear) == (string)AccessTools.DeclaredMethod(typeof(Stat), "GetValueString").Invoke(stat, null), "consumable");
        Check(Details.Effect(Kind.critical, 4, false, false, false).EndsWith(CheckText.Pick("5.94%", "5,94%")), "critical");
        Check(Details.Effect(Kind.harvestingSpeedWoodcutting, 8, false, false, false).Contains("92%"), "wood");
        Check(Details.Effect(Kind.healthregen, .6f, false, false, false).Contains(CheckText.Pick("0.07 units/s (1 HP every 15 s)", "0,07 ед./с (1 ХП каждые 15 сек.)")), "tick");
        Check(Details.Effect(Kind.healthregen, 1.1f, true, false, true).Contains(CheckText.Pick("0.2 units/s (1.5 HP every 7.5 s)", "0,2 ед./с (1,5 ХП каждые 7,5 сек.)")), "fast tick");
        Check(Details.Effect(Kind.healthregen, 5, true, true, true).Contains(CheckText.Pick("blocked", "заблокирована")), "blocked");
    }
    static void Verify(int extra, bool widerFirst)
    {
        var target = Items.Target();
        var gen = new DynamicMethod("VerifyItems", typeof(void), Type.EmptyTypes).GetILGenerator();
        var code = PatchProcessor.GetOriginalInstructions(target, gen);
        if (widerFirst) Resize(code, target, extra);
        code = Items.FormatStats(code).ToList();
        if (!widerFirst && extra > 0) Resize(code, target, extra);
        var format = AccessTools.DeclaredMethod(typeof(Items), "ItemValue");
        int append = code.FindIndex(c => c.Calls(AccessTools.DeclaredMethod(typeof(Details), "Append")));
        int rows = code.FindIndex(c => c.Calls(AccessTools.DeclaredMethod(typeof(Details), "Rows")));
        Check(rows > 0 && append > rows && Equals(code[rows-1].operand, code[append-2].operand), "card source");
        Check(code.Any(c => c.opcode == OpCodes.Ldstr && ((string)c.operand).Contains(CheckText.Pick("anvil +10%", "наковальни +10%"))), "hammer");
        var sites = Enumerable.Range(0, code.Count).Where(i => code[i].Calls(format)).ToArray();
        Check(sites.Length == 2 && Equals(code[sites[0]-3].operand, "+")
            && code[sites[1]-1].IsLdloc(), "signs");
        Check(code[sites[0]-2].IsLdloc() && code[sites[1]-2].IsLdloc()
            && Equals(code[sites[0]-2].operand, code[sites[1]-2].operand), "stat source");
        Check(code.Any(c => c.LoadsConstant(250 + extra)), "width");
        Check(code.Any(c => Equals(c.operand, "StatIcons/")) &&
            code.Count(c => c.Calls(AccessTools.DeclaredMethod(typeof(StatsHandler), "GetStatName"))) == 3, "native labels");
        // Both the hovered ID and the equipped ID feed the same outer loop.
        var add = typeof(List<int>).GetMethod("Add");
        int equipped = code.FindIndex(c => c.Calls(AccessTools.DeclaredMethod(typeof(PlayerEquipment), "GetSlot", new[] { typeof(ItemHandler.ItemType) })));
        Check(equipped > 0 && code.Take(equipped).Any(c => c.Calls(add))
            && code.Skip(equipped).Take(sites[0]-equipped).Any(c => c.Calls(add)), "comparison IDs");
        int fetch = code.FindIndex(equipped, c => c.Calls(AccessTools.DeclaredMethod(typeof(ItemHandler), "GetItem")));
        Check(fetch > equipped && fetch < sites[0] && code.Skip(sites[1]).Any(c =>
            c.operand is Label && code.Skip(equipped).Take(fetch-equipped+1).Any(x =>
                x.labels.Contains((Label)c.operand))), "comparison loop");
    }

    static void Resize(List<CodeInstruction> code, MethodInfo target, int extra)
    {
        var wider = typeof(WiderTooltips.Plugin);
        AccessTools.Field(wider, "extra").SetValue(null, extra);
        AccessTools.DeclaredMethod(wider, "Resize").Invoke(null, new object[] { code, target });
    }
}

