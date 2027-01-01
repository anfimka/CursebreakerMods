using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BetterAbilityTooltips;
using HarmonyLib;
using Ability = AbilityHandler.Ability;
using Stat = StatsHandler.StatType;

static class CheckAbilities
{
    static void Expect(string actual, string expected)
    {
        if (actual != expected) throw new Exception("Expected " + expected + ", got " + actual);
    }

    public static void Run()
    {
        var ember = new Ability { abilityId = 20, levelRequired = 1 };
        var shield = new Ability { abilityId = 68, levelRequired = 10 };
        Expect(Damage.SpellBonus(ember).ToString(), "2");
        Expect(Damage.SpellBonus(shield).ToString(), "10");
        Simulate(ember, shield);
        Expect(Preview.HomeCooldown(false, false), CheckText.Pick("600 s", "600 с"));
        Expect(Preview.HomeCooldown(true, true), CheckText.Pick("2 s", "2 с"));
        Expect(Preview.HomeCooldown(false, true), CheckText.Pick("2 / 600 s", "2 / 600 с"));
        if (Enumerable.Range(1,368).Count(id => Descriptions.Product(id) > 0) != 19)
            throw new Exception("Incomplete refinement descriptions");
        Expect(Descriptions.For(new Ability { abilityId = 20, description = "keep" }), "keep");
        Expect(Duration.Format(Duration.Seconds(null, shield)), CheckText.Pick("60 s", "60 с"));
        Expect(Duration.Format(Duration.Seconds(null, ember)), null);
        int level = 10;
        Duration.Resolver = (player, ability, seconds) => seconds + level * .25f;
        Expect(Duration.Format(Duration.Seconds(null, shield)), CheckText.Pick("62.5 s", "62,5 с"));
        level = 20;
        Expect(Duration.Format(Duration.Seconds(null, shield)), CheckText.Pick("65 s", "65 с"));
        Duration.Resolver = (p, a, seconds) => float.NaN;
        Expect(Duration.Format(Duration.Seconds(null, shield)), CheckText.Pick("60 s", "60 с"));
        Duration.Resolver = null;

        var hit = new Damage { Low = 10, High = 10 };
        Expect(hit.Range(20), "1–10");
        Expect(hit.Range(18), "10");
        Expect(hit.Range(76), "8–12");
        Expect(hit.Range(28), "8–10");
        Expect(hit.Range(68), "9–14");
        Expect(hit.Range(23), "1–3");
        Expect(hit.Range(32), "1–5");
        Expect(Duration.Format(Duration.BaseSeconds(32)), CheckText.Pick("20 s", "20 с"));
        hit.Staff = true;
        Expect(hit.Range(20), "1–8");
        hit.Rage = true;
        Expect(hit.Range(20), "1–16");
        hit.Strong = true;
        Expect(hit.Range(28), "24–30");
        Expect(hit.Range(18), "15");
        hit = new Damage();
        hit.Ranged(10, false, 10, 10);
        Expect(hit.Range(6), "1–15");
        hit.Ranged(10, true, -1, 10);
        Expect(hit.Range(46), "8–20");
        hit.Ranged(10, true, 5, 10);
        Expect(hit.Range(46), "8–10");
        StatsHandler.StatType stat;
        if (Damage.Source(68, out stat) == false || Damage.Source(12, out stat) || Damage.Source(11, out stat))
            throw new Exception("Unexpected damage profile");
        foreach (int width in new[] {250, 300, 375})
            foreach (bool widerFirst in new[] {false,true}) Layout(width, widerFirst);
        Console.WriteLine("Ability calculations, duration resolver and both tooltip patch orders verified");
    }

    // Plain data only. Do not initialize Unity components or use a live save.
    static T Empty<T>()
    {
        return (T)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(T));
    }

    static void Simulate(Ability ember, Ability shield)
    {
        var p = Empty<Player>();
        p.levels = Empty<UnitSkills>();
        var magic = Empty<UnitSkills.Skill>();
        magic.skillType = SkillsHandler.SkillType.magic;
        p.levels.skills = new List<UnitSkills.Skill> { magic };
        p.stats = Empty<UnitStats>();
        var power = Empty<StatsHandler.Stat>();
        power.value = 7;
        p.stats.stats = new Dictionary<StatsHandler.StatType, StatsHandler.Stat> {
            {StatsHandler.StatType.damageMagical, power}
        };
        p.buffs = Empty<UnitBuffs>();
        p.buffs.buffs = new List<UnitBuffs.Buff>();
        p.equipment = Empty<PlayerEquipment>();
        var slot = Empty<PlayerEquipment.EquipmentSlot>();
        slot.slotType = ItemHandler.ItemType.weapon;
        slot.itemId = 1;
        p.equipment.equipmentSlots = new List<PlayerEquipment.EquipmentSlot> { slot };
        var item = Empty<ItemHandler.Item>();
        item.typeId = 1;
        ItemHandler.instance = Empty<ItemHandler>();
        ItemHandler.instance.items = new List<ItemHandler.Item> { item };
        Expect(new Damage().Read(p, shield), null);
        Expect(new Damage().Read(p, ember), "1–10");
        power.value = 9;
        Expect(new Damage().Read(p, ember), "1–12");
        magic.xp = 30;
        Expect(new Damage().Read(p, ember), "1–13");
        item.abilityId = 20;
        Expect(new Damage().Read(p, ember), "1–11");
        var buff = Empty<UnitBuffs.Buff>();
        buff.typeId = 79;
        p.buffs.buffs.Add(buff);
        Expect(new Damage().Read(p, ember), "1–22");
        if (p.buffs.buffs.Count != 1) throw new Exception("Preview consumed buff");
        ItemHandler.instance = null;
        p.buffs.buffs.Clear();
        var rows = new Preview();
        var defence = Empty<StatsHandler.Stat>();
        defence.value = 31;
        p.stats.stats[Stat.resistancePhysical] = defence;
        p.stats.stats[Stat.resistanceRanged] = power;
        rows.Read(p, shield);
        Expect(string.Join("|", rows.Select(r => r.Value)), CheckText.Pick("60 s|+20|+20", "60 с|+20|+20"));
        buff.typeId = 20;
        buff.amount = 20;
        p.buffs.buffs.Add(buff);
        defence.value += 20;
        rows.Read(p, shield);
        Expect(string.Join("|", rows.Select(r => r.Value)), CheckText.Pick("60 s|+20|+20", "60 с|+20|+20"));
        p.buffs.buffs.Clear();
        var blessing = new Ability { abilityId = 102 };
        rows.Read(p, blessing);
        Expect(rows.Single(r => r.Label == CheckText.Pick("Damage vs undead", "Урон по нежити")).Value, "+3");
        magic.xp = SkillsHandler.GetXpRequiredForLevel(30);
        rows.Read(p, blessing);
        Expect(rows.Single(r => r.Label == CheckText.Pick("Damage vs undead", "Урон по нежити")).Value, "+6");
        var meditation = new Ability { abilityId = 152, loredescription = "keep" };
        foreach (int level in new[] {20, 29, 30, 99, 100})
        {
            magic.xp = SkillsHandler.GetXpRequiredForLevel(level);
            rows.Read(p, meditation);
            string rate = level < 30 ? CheckText.Pick("+0.6", "+0,6") : level == 30 ? CheckText.Pick("+0.8", "+0,8") : level == 99 ? "+2" : CheckText.Pick("+2.2", "+2,2");
            Expect(string.Join("|", rows.Select(r=>r.Label)), CheckText.Pick("Effect duration|Mana Restoration", "Длительность|Восстановление маны"));
            Expect(string.Join("|", rows.Select(r=>r.Value)), CheckText.Pick("60 s|", "60 с|") + rate + CheckText.Pick(" units/s", " ед./с"));
            Expect(rows[1].Icon, "StatIcons/manaregen");
            string note = Preview.MeditationNote(p);
            if (!note.Contains(CheckText.Pick("10 Sorcery levels", "10 уровней колдовства")) || (level == 100 && note.Contains(CheckText.Pick("At level", "На уровне"))) ||
                (level < 30 && !note.Contains(CheckText.Pick("At level 30 the bonus reaches +0.8 units/s", "На уровне 30 бонус составит +0,8 ед./с"))))
                throw new Exception("Meditation scaling at " + level);
            Expect(note, BetterTraitTooltips.Preview.MeditationNote(p));
            Expect(meditation.loredescription, "keep");
        }
        magic.xp = SkillsHandler.GetXpRequiredForLevel(30);
        Console.WriteLine("Meditation: single rate and next threshold verified at levels 20, 29, 30, 99 and 100");
        var healing = Empty<StatsHandler.Stat>();
        p.stats.stats[Stat.healing] = healing;
        var rayne = new Ability { abilityId = 12 };
        rows.Read(p, rayne);
        Expect(rows.Single().Value, "23");
        healing.value = 4;
        rows.Read(p, rayne);
        Expect(rows.Single().Value, "27");
        Expect(Preview.Heal(p, 12, true).ToString(), "54");
        buff.typeId = 114;
        p.buffs.buffs.Add(buff);
        rows.Read(p, rayne);
        Expect(rows.Single().Value, CheckText.Pick("13.5", "13,5"));
        buff.typeId = 92;
        rows.Read(p, rayne);
        Expect(rows.Single().Value, "0");
        p.buffs.buffs.Clear();
        rows.Read(p, new Ability { abilityId = 109 });
        Expect(rows.Single(r => r.Label == CheckText.Pick("Healing per second", "Лечение в секунду")).Value, "9");
        rows.Read(p, new Ability { abilityId = 103, cooldown = 1 });
        Expect(rows.Single().Value, CheckText.Pick("600 s", "600 с"));
        rows.Read(p, new Ability { abilityId = 88 });
        Expect(string.Join("|", rows.Select(r => r.Value)), CheckText.Pick("20 s|1|+1", "20 с|1|+1"));
        foreach (int width in Enumerable.Range(250, 126))
        {
            foreach (var line in rows)
            {
                float span;
                float left = Plugin.ValueLeft(width, line.Value, out span);
                if (left + span != 120 + (width - 250) + 50)
                    throw new Exception("Rest value misaligned: " + line.Label);
            }
        }
        Console.WriteLine("Rest values aligned with native rows at widths 250-375");
        rows.Read(p, new Ability { abilityId = 295 });
        Expect(string.Join("|", rows.Select(r => r.Value)), CheckText.Pick("7 s|+40|+500|+2|-600", "7 с|+40|+500|+2|-600"));
        foreach (var type in new[] {SkillsHandler.SkillType.archery, SkillsHandler.SkillType.alchemy,
            SkillsHandler.SkillType.swordsmanship, SkillsHandler.SkillType.defence})
        {
            var skill = Empty<UnitSkills.Skill>();
            skill.skillType = type;
            p.levels.skills.Add(skill);
        }
        ItemHandler.instance = Empty<ItemHandler>();
        ItemHandler.instance.items = new List<ItemHandler.Item> { item };
        int supported = 0;
        foreach (int id in Enumerable.Range(1,368))
        {
            var ability = new Ability { abilityId = id };
            rows.Read(p, ability);
            if (rows.Count > 0) supported++;
            if (rows.Any(r => string.IsNullOrEmpty(r.Label) || string.IsNullOrEmpty(r.Value) || string.IsNullOrEmpty(r.Icon)))
                throw new Exception("Incomplete preview for " + id);
        }
        ItemHandler.instance = null;
        Console.WriteLine("Preview sweep: {0} IDs with numeric rows", supported);
        Console.WriteLine("Healing, existing buffs, skill scaling, debuffs and Homecoming verified");
    }

    static void Layout(int width, bool widerFirst)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        var wider = typeof(WiderTooltips.Plugin);
        wider.GetField("extra", flags).SetValue(null, width - 250);
        var original = AccessTools.DeclaredMethod(typeof(UI_AbilityTooltips), "ItemTooltip",
            new[] { typeof(int), typeof(LUI.LUI_Image) });
        var gen = new DynamicMethod("VerifyRows", typeof(void), Type.EmptyTypes).GetILGenerator();
        var code = PatchProcessor.GetOriginalInstructions(original, gen);
        var locals = original.GetMethodBody().LocalVariables;
        if (locals[0].LocalType != typeof(Ability) || locals[1].LocalType != typeof(int) ||
            locals[2].LocalType != typeof(int)) throw new Exception("Ability locals changed");
        for (int pass = 0; pass < 2; pass++)
        {
            bool resize = widerFirst == (pass == 0);
            if (resize && width == 250) continue;
            var method = resize ? wider.GetMethod("Resize", flags) : typeof(Plugin).GetMethod("InsertRows", flags);
            code = ((IEnumerable<CodeInstruction>)method.Invoke(null, resize ?
                new object[] {code,original} : new object[] {code})).ToList();
        }
        var call = typeof(Plugin).GetMethod("AddRows");
        int early = code.FindIndex(ins => ins.Calls(typeof(Plugin).GetMethod("BeforeCast")));
        int cast = code.FindIndex(ins => Equals(ins.operand, "Common/Hourglass"));
        if (!code.Any(ins => Equals(ins.operand, CheckText.Pick("Cast time", "Время применения"))) ||
            code.Count(ins => Equals(ins.operand, CheckText.Pick(" s", " с"))) != 2)
            throw new Exception("Native casting label or time units");
        if (early < 6 || early >= cast || code[early-6].labels.Count == 0 ||
            code.Count(ins => ins.Calls(typeof(Descriptions).GetMethod("For"))) != 4)
            throw new Exception("Cooldown or description hook failed " + early + "/" + cast + " labels " +
                code[early-6].labels.Count + " description reads " + code.Count(ins => ins.Calls(typeof(Descriptions).GetMethod("For"))));
        int note = code.FindIndex(ins => ins.Calls(typeof(Plugin).GetMethod("BeforeLore")));
        if (note < 6 || code[note+1].opcode != OpCodes.Stloc_2 ||
            !code[note+3].LoadsField(typeof(Ability).GetField("loredescription")))
            throw new Exception("Missing Shift note before the original lore");
        int i = code.FindIndex(ins => ins.Calls(call));
        if (i < 6 || code.Count(ins => ins.Calls(call)) != 1 || code[i+1].opcode != OpCodes.Stloc_2 ||
            !code[i+3].LoadsField(typeof(Ability).GetField("spellIngredients")) ||
            !code.Any(ins => Equals(ins.operand, width))) throw new Exception("Ability row placement failed");
    }
}
