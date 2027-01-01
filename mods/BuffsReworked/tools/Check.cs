using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using BuffsReworked;
using Ability = AbilityHandler.Ability;
using Buff = UnitBuffs.Buff;

class Check
{
    static int Main(string[] dirs)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
            foreach (string dir in dirs.Take(4)) {
                string path = Path.Combine(dir, new AssemblyName(e.Name).Name + ".dll");
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        CheckText.Initialize();
        try {
            if (dirs.Length == 5) Values(dirs[3]);
            else Layout(dirs[3]);
            return 0;
        } catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    static T Empty<T>() { return (T)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(T)); }
    static void Require(bool ok, string detail) { if (!ok) throw new Exception(detail); }

    static void Layout(string ui)
    {
        var kill = AccessTools.Method(typeof(Traits),"NpcKilledByPlayer");
        var generator = new DynamicMethod("KillLayout",typeof(void),Type.EmptyTypes).GetILGenerator();
        var rewards = KillBonuses.OnKill(PatchProcessor.GetOriginalInstructions(kill,generator),generator).ToList();
        var grant = AccessTools.Method(typeof(KillBonuses),"Grant");
        Require(rewards.Count(x=>x.Calls(grant))==3,"Kill rewards");
        int branch=0;
        for(int i=0;i<rewards.Count;i++)
        {
            if (!rewards[i].LoadsConstant(75)) continue;
            var rule=KillBonuses.All[branch++];
            int j=rewards.FindIndex(x=>x.labels.Contains((Label)rewards[i+1].operand));
            int k=rewards.FindIndex(j,x=>x.Calls(grant));
            Require(j>i+1 && ((FieldInfo)rewards[j+1].operand).Name=="_"+rule.Trait &&
                rewards[k-3].LoadsConstant(rule.Id) && Equals(rewards[k-2].operand,60f) &&
                Equals(rewards[k-1].operand,1f),"Failed roll must skip only unrelated perks");
        }
        Require(branch==3,"Three independent chance checks");
        Console.WriteLine("All three damage branches bypass RNG, other perk checks preserved");
        var hit = AccessTools.Method(typeof(UnitAttacks),"AbilityAttackHit");
        var originalHit = PatchProcessor.GetOriginalInstructions(hit);
        var replaced = Plugin.ArrowRecast(originalHit).ToList();
        int index = replaced.FindIndex(x=>x.Calls(AccessTools.Method(typeof(Plugin),"KeepPlayerArrows")));
        Require(index>0 && replaced[index-1].LoadsConstant(35) &&
            replaced.Skip(Math.Max(0,index-18)).Take(18).Any(x=>x.LoadsConstant(92)), "Fire recast branch");
        var method = AccessTools.DeclaredMethod(typeof(UI_AbilityTooltips), "ItemTooltip", new[] {typeof(int),typeof(LUI.LUI_Image)});
        Require(method.GetMethodBody().LocalVariables[0].LocalType == typeof(Ability), "Spell local changed");
        foreach (bool better in new[] {false,true})
        {
            var gen = new DynamicMethod("CheckLayout", typeof(void), Type.EmptyTypes).GetILGenerator();
            IEnumerable<CodeInstruction> code = PatchProcessor.GetOriginalInstructions(method, gen);
            if (better)
            {
                string path = Path.Combine(ui, "BetterAbilityTooltips.dll");
                if (!File.Exists(path)) continue;
                var plugin = Assembly.LoadFrom(path).GetType("BetterAbilityTooltips.Plugin");
                code = (IEnumerable<CodeInstruction>)AccessTools.Method(plugin,"InsertRows").Invoke(null, new object[]{code});
            }
            var patched = Tooltips.Descriptions(code).ToList();
            Require(patched.Count(i=>i.Calls(AccessTools.Method(typeof(Tooltips),"Describe")))==4, "Normal/Shift");
            Console.WriteLine("Description layout verified, BetterUI=" + better);
        }
    }

    static void Values(string ui)
    {
        int[] spells = {10,68,150,151,152,102,92,341};
        int[] buffs = {19,20,68,69,70,39,35,109};
        var handler = Empty<AbilityHandler>();
        handler.abilities = Enumerable.Range(0,369).Select(i=>new Ability {abilityId=i, cooldown=120, manaRequirement=25}).ToList();
        Plugin.Configure(handler);
        foreach (var a in handler.abilities)
        {
            bool target = spells.Contains(a.abilityId);
            Require(a.cooldown == (target ? 30 : 120) && a.manaRequirement==25, "Cooldown or mana");
            Require((Tooltips.Describe("original",a)!="original")==target, "Scope");
        }
        var p = Empty<Player>();
        Player.instance = p;
        p.buffs = Empty<UnitBuffs>();
        p.buffs.buffs = new List<Buff>();
        p.levels = Empty<UnitSkills>();
        var skill = Empty<UnitSkills.Skill>();
        skill.skillType = SkillsHandler.SkillType.magic;
        var bow = Empty<UnitSkills.Skill>();
        bow.skillType = SkillsHandler.SkillType.archery;
        var alchemy = Empty<UnitSkills.Skill>();
        alchemy.skillType = SkillsHandler.SkillType.alchemy;
        p.levels.skills = new List<UnitSkills.Skill> {skill,bow,alchemy};
        var attack = Empty<UnitAttacks>();
        attack.unit = p;
        Require(Plugin.Seconds(1)==60 && Plugin.Seconds(10)==82 && Plugin.Seconds(50)==324 &&
                Plugin.Seconds(99)==1747 && Plugin.Seconds(100)==0, "Formula");
        for (int i=0;i<spells.Length;i++)
        {
            var b = Empty<Buff>();
            b.typeId=buffs[i];
            b.amount=13;
            p.buffs.buffs.Add(b);
            var spell = attack.currentAbility = handler.abilities[spells[i]];
            for (int level=1;level<=100;level++)
            {
                skill.xp=bow.xp=alchemy.xp=SkillsHandler.GetXpRequiredForLevel(level);
                if (spell.abilityId==92) Plugin.KeepPlayerArrows(p.buffs,35);
                b.endTimer=5;
                b.saved=true;
                Plugin.AfterCast(attack);
                int seconds=Plugin.Seconds(level);
                Require(b.endTimer==seconds && b.totalTime==Math.Max(1,seconds) && !b.saved && b.amount==13,
                    "Lifetime at " + level + " for " + spell.abilityId + " got " + b.endTimer);
                float preview=Tooltips.Resolve(p,spell,-1);
                string text="";
                bool normal=Tooltips.Format(preview,ref text);
                Require(level<100 ? normal && preview==seconds : !normal && text=="∞", "Preview");
                string description=Tooltips.Describe("",spell);
                Require(description.Contains(CheckText.Pick("3.5%", "3,5%")) && description.Contains(CheckText.Pick("Effect duration ", "Длительность ") + (level==100 ? "∞" : seconds+CheckText.Pick(" s", " с"))), "Standalone");
            }
            string remaining="";
            Tooltips.Remaining(b,ref remaining);
            Require(remaining==CheckText.Pick("Remaining: ∞", "Осталось: ∞"),"Active effect");
            attack.currentAbility=handler.abilities[14];
            b.endTimer=9;
            Plugin.AfterCast(attack);
            Require(b.endTimer==9,"Duplicate name");
        }
        foreach (int archery in new[]{1,50,100})
        foreach (int magic in new[]{1,80,100})
        foreach (int brewing in new[]{1,60,100})
        {
            skill.xp=SkillsHandler.GetXpRequiredForLevel(magic);
            bow.xp=SkillsHandler.GetXpRequiredForLevel(archery);
            alchemy.xp=SkillsHandler.GetXpRequiredForLevel(brewing);
            foreach (int id in spells)
            {
                var spell=attack.currentAbility=handler.abilities[id];
                int expected=Plugin.Seconds(id==92 ? Math.Max(archery,brewing) :
                    id==341 ? Math.Max(archery,magic) : magic);
                Plugin.AfterCast(attack);
                Require(p.buffs.GetBuff(Plugin.Effects[id]).endTimer==expected &&
                    Tooltips.Resolve(p,spell,-1)==(expected==0 ? float.MaxValue : expected),"Mixed skills " + id);
                if (id==92 || id==341)
                    Require(Tooltips.Describe("",spell).Contains(CheckText.Pick("Archery or ", "стрельба из лука или ") +
                        (id==92 ? CheckText.Pick("Alchemy", "алхимия") : CheckText.Pick("Sorcery", "колдовство"))), "Arrow rule");
            }
        }
        Require(p.buffs.buffs.Count==buffs.Length,"Stacked effects");
        DialogueHandler.instance=Empty<DialogueHandler>();
        p.buffs.buffsToAddAfterLoop=new List<Buff>();
        p.buffs.buffsToRemoveAFterLoop=new List<Buff>();
        foreach (var b in p.buffs.buffs)
        {
            b.frequencyTimer=100000;
            Plugin.SetLifetime(b,0);
        }
        var finite=Empty<Buff>();
        finite.frequencyTimer=100000;
        finite.endTimer=60;
        p.buffs.buffs.Add(finite);
        p.buffs.Tick250(.25f);
        Require(finite.endTimer==59.75f && p.buffs.buffs.Count==buffs.Length+1,"Game tick");
        p.buffs.buffs.Remove(finite);
        p.buffs.Tick250(3600);
        Require(p.buffs.buffs.Count==buffs.Length && p.buffs.buffs.All(b=>b.endTimer==0),"Permanent tick");
        Console.WriteLine("Game Tick250 kept all eight effects after one simulated hour");
        BuffsHandler.instance=Empty<BuffsHandler>();
        BuffsHandler.instance.buffs=buffs.Select(i=>new BuffsHandler.BuffTemplate {typeId=i}).ToList();
        p.buffs.duringLoop=true;
        p.buffs.RemoveBuffsOnDeath();
        Plugin.AfterDeath(p.buffs);
        Require(p.buffs.buffsToRemoveAFterLoop.Count==buffs.Length && p.buffs.buffsToRemoveAFterLoop.Distinct().Count()==buffs.Length,
            "Death removal queue");
        foreach (var name in new[]{"BetterAbilityTooltips","BetterTraitTooltips"})
        {
            string path=Path.Combine(ui,name+".dll");
            if (!File.Exists(path)) continue;
            var duration=Assembly.LoadFrom(path).GetType(name+".Duration");
            duration.GetProperty("Resolver").SetValue(null,new Func<Player,Ability,float,float>(Tooltips.Resolve),null);
            var read=duration.GetMethod("Seconds");
            var format=duration.GetMethod("Format",BindingFlags.Static|BindingFlags.NonPublic);
            foreach(int level in new[]{10,50,99,100})
            {
                skill.xp=bow.xp=alchemy.xp=SkillsHandler.GetXpRequiredForLevel(level);
                foreach(int id in spells)
                {
                    float value=(float)read.Invoke(null,new object[]{p,handler.abilities[id]});
                    string label=null;
                    if(Tooltips.Format(value,ref label)) label=(string)format.Invoke(null,new object[]{value});
                    Require(label==(level==100?"∞":Plugin.Seconds(level)+CheckText.Pick(" s", " с")),name+" mismatch");
                }
            }
            Console.WriteLine(name+" duration values verified");
        }
        Console.WriteLine("369 IDs, 800 level checks, 216 mixed skill checks, recasts and permanent timers verified");
        Kills(p);
        TraitSheet(ui);
    }

    static void Kills(Player p)
    {
        var buffs=p.buffs;
        buffs.unit=p;
        buffs.buffs.Clear();
        buffs.buffsToRemoveAFterLoop.Clear();
        p.stats=Empty<UnitStats>();
        p.stats.stats=new Dictionary<StatsHandler.StatType,StatsHandler.Stat>();
        UI_Buffs.instance=Empty<UI_Buffs>();
        UI_Buffs.instance.buffs=new List<UI_Buffs.Buff>();
        var traits=Empty<Traits>();
        traits.traitTemplates=KillBonuses.All.ToDictionary(b=>b.Trait,b=>new Traits.Trait {id=b.Trait});
        KillBonuses.Descriptions(traits);
        foreach(var b in KillBonuses.All)
        {
            BuffsHandler.instance.buffs.Add(new BuffsHandler.BuffTemplate {typeId=b.Id});
            Require(traits.traitTemplates[b.Trait].description.Contains(CheckText.Pick("60 s", "60 с")),"Standalone trait");
            buffs.duringLoop=true;
            var active=KillBonuses.Grant(buffs,b.Id,60,1);
            Require(active.amount==1 && active.endTimer==60,"First stack");
            KillBonuses.Grant(buffs,b.Id,60,1);
            Require(active.amount==2 && buffs.buffsToAddAfterLoop.Count==1,"Queued kills");
            buffs.duringLoop=false;
            buffs.buffsToAddAfterLoop.Clear();
            buffs.buffs.Add(active);
            active.frequencyTimer=300;
            p.stats.stats[b.StatType]=new StatsHandler.Stat {value=12};
            for(int n=3;n<=11;n++)
            {
                active.endTimer=1;
                var result=KillBonuses.Grant(buffs,b.Id,60,1);
                int stacks=Math.Min(10,n);
                Require(result==active && active.amount==stacks && active.endTimer==60 &&
                    active.totalTime==60 && p.stats.GetStatValue(b.StatType)==10+stacks,"Stack cap/refresh");
            }
            string text="";
            KillBonuses.Active(active,ref text);
            Require(text.Contains("+10") && text.Contains(CheckText.Pick("60 s", "60 с")),"Active bonus");
        }
        buffs.Tick250(59);
        Require(buffs.buffs.Count==3 && buffs.buffs.All(x=>x.endTimer==1),"Independent timers");
        KillBonuses.Grant(buffs,44,60,1);
        Require(buffs.GetBuff(44).endTimer==60 && buffs.GetBuff(45).endTimer==1 &&
            buffs.GetBuff(91).endTimer==1,"Only matching kills refresh");
        buffs.RemoveBuffs(45);
        buffs.RemoveBuffs(91);
        Require(p.stats.GetStatValue(StatsHandler.StatType.damagePhysical)==10 &&
            p.stats.GetStatValue(StatsHandler.StatType.damageRanged)==10 &&
            p.stats.GetStatValue(StatsHandler.StatType.damageMagical)==20,"Exact removal");
        buffs.RemoveBuffs(44);
        Require(p.stats.GetStatValue(StatsHandler.StatType.damageMagical)==10,"No residual damage");
        Console.WriteLine("Kill stacking, queued rewards, cap, independent timers and removal verified");
    }

    static void TraitSheet(string ui)
    {
        string path=Path.Combine(ui,"BetterTraitTooltips.dll");
        if(!File.Exists(path))return;
        var asm=Assembly.LoadFrom(path);
        var sheet=asm.GetType("BetterTraitTooltips.Sheet");
        KillBonuses.BindSheet(sheet);
        var data=(System.Collections.IList)Activator.CreateInstance(sheet,true);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        foreach(var b in KillBonuses.All)
        {
            sheet.GetMethod("Read",flags).Invoke(data,new object[]{b.Trait,new Traits.Trait {id=b.Trait},null});
            KillBonuses.UpdateSheet(data,b.Trait);
            var line=data[0].GetType();
            Require(data.Count==2 && (string)line.GetField("Label",flags).GetValue(data[0])==b.Label &&
                (string)line.GetField("Value",flags).GetValue(data[0])=="+1" &&
                (string)line.GetField("Value",flags).GetValue(data[1])==CheckText.Pick("60 s", "60 с"),"Trait rows");
            foreach(bool shift in new[]{false,true})
            {
                var format=asm.GetType("BetterTraitTooltips.Plugin").GetMethod("Format",BindingFlags.NonPublic|BindingFlags.Static);
                var text=(string)format.Invoke(null,new object[]{"old <color=yellow>cost</color>",data,shift});
                Require(text.Contains("+10") && text.Contains("cost") && !text.Contains("old") &&
                    text.Contains(CheckText.Pick("shared timer", "общий таймер"))==shift,"Shift description");
            }
        }
        Console.WriteLine("Trait details, price and Shift verified");
    }
}
