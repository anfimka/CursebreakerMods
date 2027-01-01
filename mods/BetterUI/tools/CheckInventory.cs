using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using BetterInventory;
using Stat = StatsHandler.StatType;
using Equipment = UI_BottomRightTabs_Equipment;

static class CheckInventory
{
    public static void Run()
    {
        var cells = Layout.Cells;
        if (cells[Stat.resistancePhysical].Y >= cells[Stat.resistanceRanged].Y ||
            cells[Stat.resistanceRanged].Y >= cells[Stat.resistanceMagical].Y)
            throw new Exception("Unexpected defence row order");
        var expected = Enum.GetValues(typeof(Stat)).Cast<Stat>().Where(s => s != Stat.none).ToArray();
        if (expected.Length != cells.Count || !expected.All(cells.ContainsKey))
            throw new Exception("Equipment stat coverage changed");
        var columns = cells.Values.GroupBy(p => p.X).OrderBy(g => g.Key).ToArray();
        if (columns.Length != 2 || columns[0].Key + Layout.Column > columns[1].Key ||
            Layout.LabelX < 25 || Layout.LabelX + Layout.LabelWidth > Layout.ValueX ||
            Layout.ValueX + Layout.ValueWidth > Layout.Column)
            throw new Exception("Overlapping equipment columns");
        foreach (var column in columns)
        {
            int bottom = 0;
            foreach (var point in column.OrderBy(p => p.Y))
            {
                if (point.Y < bottom || point.X < 0 || point.X + Layout.Column > Layout.Width)
                    throw new Exception("Overlapping equipment rows");
                bottom = point.Y + Layout.RowHeight;
            }
            if (bottom > Layout.Height) throw new Exception("Equipment rows outside panel");
        }
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var type = typeof(Equipment);
        var draw = type.GetMethod("Draw", flags);
        var hook = typeof(Plugin).GetMethod("Arrange", BindingFlags.Static | BindingFlags.NonPublic);
        if (draw == null || hook == null) throw new MissingMethodException("Equipment hook");
        foreach (var arg in hook.GetParameters().Skip(1))
        {
            var field = type.GetField(arg.Name.Substring(3), flags);
            if (field == null || field.FieldType != arg.ParameterType) throw new MissingFieldException(arg.Name);
        }
        var gen = new DynamicMethod("VerifyRows", typeof(void), Type.EmptyTypes).GetILGenerator();
        var code = PatchProcessor.GetOriginalInstructions(type.GetMethod("AddStat", flags), gen);
        var controls = code.Select(i => i.operand as MethodInfo)
            .Where(m => m != null && m.DeclaringType == typeof(LUI.LUI_Core))
            .Select(m => m.Name).ToArray();
        if (!controls.SequenceEqual(new[]{"AddButton","AddImage","AddText","AddText"}))
            throw new Exception("Unexpected equipment controls");
        foreach (var stat in expected)
        {
            string text = new Details().Describe(stat);
            if (string.IsNullOrWhiteSpace(text)) throw new Exception("Missing tooltip " + stat);
            if (stat.ToString().StartsWith("resistance") &&
                (!text.Contains(CheckText.Pick("attacker's accuracy", "точности атакующего")) || text.Contains("%")))
                throw new Exception("Unexpected defence explanation");
        }
        var d = new Details { Value = 1 };
        Expect(d, Stat.healthregen, CheckText.Pick("1 HP every 15 s.", "1 ХП каждые 15 сек."));
        d.Innate = true;
        Expect(d, Stat.healthregen, CheckText.Pick("2 HP every 7.5 s.", "2 ХП каждые 7,5 сек."));
        d.Halved = true;
        Expect(d, Stat.healthregen, CheckText.Pick("1 HP every 7.5 s.", "1 ХП каждые 7,5 сек."));
        d.Blocked = true;
        Expect(d, Stat.healthregen, CheckText.Pick("blocked", "заблокировано"));
        d.Value = 49;
        Expect(d, Stat.health, CheckText.Pick("of 24", "из 24"));
        Expect(new Details { Value = 2 }, Stat.manaregen, CheckText.Pick("0.5 mana per second.", "0,5 ед. маны в секунду."));
        Expect(new Details { Value = 8 }, Stat.critical, CheckText.Pick("9.9%", "9,9%"));
        d = new Details { Value = 15, Level = 20, AttackBonus = 11 };
        Expect(d, Stat.damagePhysical, CheckText.Pick("Base damage 26", "Базовый урон 26"));
        d.Bow = true;
        Expect(d, Stat.damageRanged, CheckText.Pick("up to 39", "до 39"));
        d.Bow = false;
        d.Crossbow = true;
        Expect(d, Stat.damageRanged, CheckText.Pick("up to 52", "до 52"));
        Expect(d, Stat.accuracyPhysical, CheckText.Pick("accuracy 35", "точность 35"));
        d.OutdoorsBonus = true;
        Expect(d, Stat.accuracyPhysical, CheckText.Pick("accuracy 85", "точность 85"));
        d.OutdoorsBonus = false;
        d.IndoorBuff = true;
        Expect(d, Stat.accuracyMagical, CheckText.Pick("accuracy 70", "точность 70"));
        d.DoubleHeal = true;
        d.HealName = CheckText.Pick("Heal", "Лечение");
        Expect(d, Stat.healing, CheckText.Pick("restores 64 HP", "восстановит 64 ХП"));
        var rain = new Details { Level = 20, HealName = CheckText.Pick("Rain", "Рейн") };
        Expect(rain, Stat.healing, CheckText.Pick("“Rain” restores 17 HP.", "«Рейн» восстановит 17 ХП."));
        if (rain.Describe(Stat.healthregen).Contains(CheckText.Pick("minute", "минут")) || rain.Describe(Stat.manaregen).Contains(CheckText.Pick("minute", "минут")))
            throw new Exception("Unexpected per-minute estimate");
        Console.WriteLine("All stat descriptions and contextual calculations verified");
        Console.WriteLine("Equipment: {0} stats, {1} + {2} rows, icon order and hook fields verified",
            cells.Count, columns[0].Count(), columns[1].Count());
    }

    static void Expect(Details d, Stat stat, params string[] parts)
    {
        string text = d.Describe(stat);
        foreach (string part in parts)
            if (!text.Contains(part)) throw new Exception(stat + " missing " + part + " in " + text);
    }
}
