using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Xml;
using HarmonyLib;
using BetterTraitTooltips;
using Ability = AbilityHandler.Ability;
using Stat = StatsHandler.StatType;
using Skill = SkillsHandler.SkillType;

static class CheckTraits
{
    static T Empty<T>()
    {
        return (T)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(T));
    }

    static void Check(bool ok, string detail)
    {
        if (!ok) throw new Exception("Trait tooltip: " + detail);
    }

    public static void Run()
    {
        foreach (int width in new[] {250,300,375})
            foreach (bool first in new[] {false,true}) Layout(width,first);
        Check(!typeof(Plugin).Assembly.GetReferencedAssemblies().Any(a=>a.Name=="BetterAbilityTooltips"), "hard dependency");
        Console.WriteLine("Trait layout and both tooltip patch orders verified");
    }

    public static void Values(string managed)
    {
        var p = Empty<Player>();
        p.levels = Empty<UnitSkills>();
        p.levels.skills = new List<UnitSkills.Skill>();
        foreach (var skill in new[] {Skill.magic, Skill.swordsmanship, Skill.archery, Skill.defence})
            p.levels.skills.Add(new UnitSkills.Skill { skillType = skill, xp = SkillsHandler.GetXpRequiredForLevel(30) });
        p.buffs = Empty<UnitBuffs>();
        p.buffs.buffs = new List<UnitBuffs.Buff>();
        p.stats = Empty<UnitStats>();
        p.stats.stats = new Dictionary<Stat,StatsHandler.Stat>();
        foreach (var stat in new[] {Stat.health,Stat.mana,Stat.damageMagical,Stat.damagePhysical,Stat.damageRanged})
            p.stats.stats[stat] = new StatsHandler.Stat { value = 105 };
        AbilityHandler.instance = Empty<AbilityHandler>();
        AbilityHandler.instance.abilities = new List<Ability>();
        AbilityHandler.instance.ManualStart();
        var entries = new Dictionary<int,Traits.Trait>();
        foreach (string file in Directory.GetFiles(Path.Combine(managed,@"..\Data\XMLs\Traits"),"Traits*.xml"))
        {
            var xml = new XmlDocument();
            xml.Load(file);
            foreach (XmlElement e in xml.SelectNodes("/traits/trait"))
            {
                int id = int.Parse(e.GetAttribute("id"));
                int spell;
                if (int.TryParse(e.GetAttribute("learnability"),out spell))
                    Check(AbilityHandler.instance.GetAbility(spell)!=null, "missing ability " + spell);
                entries.Add(id,new Traits.Trait { id=id, learnAbility=spell, description=e.GetAttribute("description") });
            }
        }
        Check(entries.Count==165 && entries.Values.Count(t=>t.learnAbility>0)==18, "review XML coverage");
        foreach (int id in Enumerable.Range(1,24).Concat(new[]{27,28,29})) entries.Add(id,new Traits.Trait());
        var skipped = new HashSet<int> {1,2,5,6,7,8,10,25,26,28,29,295,1200};
        var s = new Sheet();
        foreach (var e in entries)
        {
            s.Read(e.Key,e.Value,p);
            Check((s.Count==0)==skipped.Contains(e.Key),"coverage for " + e.Key);
            Check(s.All(r=>!string.IsNullOrEmpty(r.Value) && !string.IsNullOrEmpty(r.Label)), "empty row " + e.Key);
        }
        Action<int,string> values = (id, expected) => {
            s.Read(id, entries[id],p);
            string actual = string.Join("|",s.Select(r=>r.Value));
            Check(actual==expected, id + " got " + actual);
        };
        values(208,CheckText.Pick("25|120 s|1 s|60 s|+4", "25|120 с|1 с|60 с|+4"));
        values(209,CheckText.Pick("25|120 s|1 s|60 s|+4", "25|120 с|1 с|60 с|+4"));
        values(210,CheckText.Pick("180 s|1 s|60 s|+0.8 units/s", "180 с|1 с|60 с|+0,8 ед./с"));
        Check(s.Note.Contains("40") && s.Note.Contains(CheckText.Pick("+1 units/s", "+1 ед./с")), "next level");
        Check(s.Single(r=>r.Icon=="StatIcons/manaregen").Label==CheckText.Pick("Mana Restoration", "Восстановление маны"),"mana label");
        p.levels.skills[0].xp = SkillsHandler.GetXpRequiredForLevel(25);
        values(210,CheckText.Pick("180 s|1 s|60 s|+0.6 units/s", "180 с|1 с|60 с|+0,6 ед./с"));
        Check(s.Note.Contains(CheckText.Pick("+0.8 units/s", "+0,8 ед./с")) && !s.Note.Contains("+4"),"mana threshold");
        p.levels.skills[0].xp = SkillsHandler.GetXpRequiredForLevel(30);
        const string cost = "\n\n<color=yellow>Стоимость 2500</color>";
        LabelsAndText(entries, p, cost);
        string initial = "Заклинание" + cost;
        Check(Plugin.Format(initial,s,false)==initial+CheckText.Pick("\n\n<color=#E4C888>Left Shift for details</color>", "\n\n<color=#E4C888>Левый Shift — подробности</color>"), "collapsed");
        Check(Plugin.Format(initial,s,true).Contains(s.Note) && Plugin.Format(initial,s,true).Contains(cost), "expanded");
        p.levels.skills[0].xp = SkillsHandler.GetXpRequiredForLevel(39);
        values(208,CheckText.Pick("25|120 s|1 s|60 s|+4", "25|120 с|1 с|60 с|+4"));
        p.levels.skills[0].xp = SkillsHandler.GetXpRequiredForLevel(40);
        values(208,CheckText.Pick("25|120 s|1 s|60 s|+5", "25|120 с|1 с|60 с|+5"));
        values(47,CheckText.Pick("+5%|+10|+0.16 units/s", "+5%|+10|+0,16 ед./с"));
        values(175,"+10");
        Check(s.Single().Label==CheckText.Pick("Melee Protection", "Защита от атак ближнего боя"),"parry");
        values(235,CheckText.Pick("30 s|0.5 s|2 s|+200|+200", "30 с|0,5 с|2 с|+200|+200"));
        Check(s.Any(r=>r.Label==CheckText.Pick("Ranged Protection", "Защита от атак дальнего боя")),"shield");
        values(168,CheckText.Pick("4.95%|+50%", "4,95%|+50%"));
        values(245,CheckText.Pick("19.8%|36|2 s|30 s", "19,8%|36|2 с|30 с"));
        values(246,CheckText.Pick("19.8%|36–54|2 s|30 s", "19,8%|36–54|2 с|30 с"));
        Duration.Resolver = (player, ability, seconds) => seconds + 10;
        values(208,CheckText.Pick("25|120 s|1 s|70 s|+5", "25|120 с|1 с|70 с|+5"));
        Duration.Resolver = null;
        values(192,CheckText.Pick("19.8%|+10", "19,8%|+10"));
        values(237,CheckText.Pick("+15|15 s", "+15|15 с"));
        Check(Plugin.Format("Щит, 5 секунд" + cost,s,true)==s.Description+cost+"\n\n<color=#E4C888>"+s.Note+"</color>", "corrected description and cost");
        values(256,CheckText.Pick("14.85%|+21", "14,85%|+21"));
        values(293,"×2|+58");
        p.buffs.buffs.Add(new UnitBuffs.Buff {typeId=114});
        values(293,"×2|+29");
        Check(p.buffs.buffs.Count==1, "preview changed buffs");
        // A separate plain data fixture for the read-only refining path.
        p.attacks = Empty<UnitAttacks>();
        p.buffs.buffs.Clear();
        HarvestablesHandler.instance = Empty<HarvestablesHandler>();
        HarvestablesHandler.instance.harvestablesList = new List<HarvestablesHandler.HarvestableTemplate>();
        ItemHandler.instance = Empty<ItemHandler>();
        ItemHandler.instance.items = new List<ItemHandler.Item>();
        foreach (var input in new[]{33,34,105,186,187,188,189,61,62,977,2000,2001,2002,2003,2004,2005,2009,2010,2011})
            ItemHandler.instance.items.Add(new ItemHandler.Item { typeId=input, level=10 });
        Traits.instance = Empty<Traits>();
        Traits.instance.unlockedTraits = new List<int>();
        p.stats.stats[Stat.healthregen] = new StatsHandler.Stat { value=1 };
        values(48,CheckText.Pick("+5%|+5|+0.07 units/s", "+5%|+5|+0,07 ед./с"));
        Traits.instance.unlockedTraits.Add(48);
        p.stats.stats[Stat.healthregen].value=1.5f;
        values(48,CheckText.Pick("+5%|+5|+0.07 units/s", "+5%|+5|+0,07 ед./с"));
        p.buffs.buffs.Add(new UnitBuffs.Buff {typeId=90});
        values(48,CheckText.Pick("+5%|+5|0 units/s", "+5%|+5|0 ед./с"));
        p.buffs.buffs.Clear();
        Traits.instance.unlockedTraits.Clear();
        values(48,CheckText.Pick("+5%|+5|0 units/s", "+5%|+5|0 ед./с"));
        values(198,CheckText.Pick("1 → 1|37.5|37.5", "1 → 1|37,5|37,5"));
        values(203,"1 → 1|10|10");
        values(199,"1 → 1|75|75");
        Traits.instance.unlockedTraits.Add(31);
        values(199,CheckText.Pick("1 → 1|75|78.75", "1 → 1|75|78,75"));
        foreach (int id in new[]{198,199,200,203,221,222,223,224,225,226,227,228,229,230,231,232,233,234,276})
        {
            s.Read(id, entries[id],p);
            Check(s.Count==3,"refining " + id);
        }
        Check(Traits.instance.unlockedTraits.Count==1, "preview changed perks");
        Traits.instance = null;
        ItemHandler.instance = null;
        HarvestablesHandler.instance = null;
        AbilityHandler.instance = null;
        Console.WriteLine("Traits verified: {0}/{1} with numeric rows, 18 ability links, scaling and refining",entries.Count-skipped.Count,entries.Count);
    }

    static void LabelsAndText(Dictionary<int,Traits.Trait> entries, Player p, string cost)
    {
        var sheet = new Sheet();
        foreach (var e in entries)
        {
            int id = e.Key;
            sheet.Read(id,e.Value,p);
            Check(!sheet.Any(r=>new[]{"Получаемый опыт","Макс. здоровье","Макс. мана","Урон магией","Особое качество","Регенерация маны","Мана в секунду","Ближняя защита","Защита от выстрелов","Урон от выстрелов","Защита от магии"}.Contains(r.Label)), "old label " + id);
            Check(!sheet.Any(r=>r.Label=="Базовое время" || r.Label=="Расход маны"), "ambiguous field " + id);
            if (e.Value.learnAbility > 0)
            {
                var a = AbilityHandler.instance.GetAbility(e.Value.learnAbility);
                int row = 0;
                if (a.manaRequirement > 0)
                    Check(sheet[row].Icon=="Common/Mana" && sheet[row++].Label==CheckText.Pick("Mana cost", "Затраты маны"), "mana cost " + id);
                if (a.cooldown > 0)
                    Check(sheet[row].Icon=="Common/Cooldown" && sheet[row++].Label==CheckText.Pick("Cooldown", "Перезарядка"), "cooldown " + id);
                if (a.attackTime > 0)
                    Check(sheet[row].Icon=="Common/Hourglass" && sheet[row].Label==CheckText.Pick("Cast time", "Время применения") &&
                        sheet[row].Value==Duration.Format(a.attackTime), "cast time " + id);
            }
            if (id==210) Check(sheet[2].Label==CheckText.Pick("Effect duration", "Длительность"), "effect duration");
            if (id==274 || id==275) Check(sheet.Any(r=>r.Label==CheckText.Pick("Gathering time", "Время добычи")), "harvesting time");
            if ((id>=12 && id<=23) || (id>=30 && id<=53))
                Check(sheet.Any(r=>r.Label==CheckText.Pick("Skill XP gained", "Получаемый опыт навыка")), "skill XP " + id);
            if (new[]{37,38,39,49,50,51}.Contains(id))
            {
                Check(sheet.Single(r=>r.Label==CheckText.Pick("Exceptional quality chance", "Шанс исключительного качества")).Value==(id<49?CheckText.Pick("4.95%", "4,95%"):CheckText.Pick("6.93%", "6,93%")), "quality " + id);
                Check(sheet.Note.Contains(CheckText.Pick("25% larger", "25% больше")) && sheet.Note.Contains(CheckText.Pick("25% smaller", "25% меньше")), "quality details");
            }
            string text = (e.Value.description ?? "").Replace("\\n","\n");
            if (!text.Contains("<color=green>")) continue;
            string result = Plugin.Format(text+cost,sheet,true);
            Check(result.Contains(cost) && result.StartsWith(text.Split(new[]{"<color=green>"},StringSplitOptions.None)[0].TrimEnd()), "cost/lore " + id);
            bool keep = id==41 || id==53 || id==214 || new[]{280,281,283,287,288,289,290,291}.Contains(id);
            Check(result.Contains("<color=green>")==keep, "green effect " + id);
            if (id==41 || id==53) Check(result.Contains("tavern") && !result.Contains("5%"), "cooking recipes");
        }
        sheet.Read(50,entries[50],p);
        string tailor = "Художественный текст.\n\n<color=green> Шанс повышен. </color>\n\n<color=green> +5% к опыту. </color>";
        foreach (bool shift in new[]{false,true})
            Check(Plugin.Format(tailor+cost,sheet,shift).StartsWith("Художественный текст."+cost+"\n\n"), "translated tailor");
        Console.WriteLine("Trait labels, exceptional gear, lore and unique crafting instructions verified");
    }

    static void Layout(int width, bool first)
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var wider = typeof(WiderTooltips.Plugin);
        wider.GetField("extra",flags).SetValue(null,width-250);
        var original = typeof(UI_TraitTooltips).GetMethod("Tooltip",new[]{typeof(int),typeof(LUI.LUI_Image)});
        var gen = new DynamicMethod("VerifyTraitRows",typeof(void),Type.EmptyTypes).GetILGenerator();
        var code = PatchProcessor.GetOriginalInstructions(original,gen);
        var locals = original.GetMethodBody().LocalVariables;
        Check(locals[1].LocalType==typeof(int) && locals[4].LocalType==typeof(LUI.LUI_Text),"native locals changed");
        for (int pass=0; pass<2; pass++)
        {
            if (first==(pass==0))
            {
                if (width>250) code = ((IEnumerable<CodeInstruction>)wider.GetMethod("Resize",flags)
                    .Invoke(null,new object[]{code,original})).ToList();
            }
            else code = Plugin.InsertRows(code).ToList();
        }
        int index = code.FindIndex(c=>c.Calls(typeof(Plugin).GetMethod("Draw")));
        Check(index>6 && code[index+1].Calls(AccessTools.Method(typeof(LUI.LUIRect),"SetSize",new[]{typeof(float),typeof(float)}))
            && code.Any(c=>Equals(c.operand,width)), "layout " + width);
    }
}
