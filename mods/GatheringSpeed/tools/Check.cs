using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Collections.Generic;
using GatheringSpeed;
using BepInEx.Configuration;
using Skill = SkillsHandler.SkillType;

class Check
{
    static void Main(string[] dirs)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
            foreach (string dir in dirs) {
                string path = Path.Combine(dir, new AssemblyName(e.Name).Name + ".dll");
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        CheckText.Initialize();
        Run(dirs[2], Path.Combine(dirs[0], "..", "Data", "XMLs", "Harvestables", "HarvestableInfo.xml"));
    }

    static T Empty<T>() { return (T)FormatterServices.GetUninitializedObject(typeof(T)); }
    static void Near(float actual, float expected)
    {
        if (float.IsNaN(actual) || Math.Abs(actual - expected) > 0.00001f)
            throw new Exception(actual + " != " + expected);
    }

    static void Run(string dir, string xml)
    {
        string legacy = Path.Combine(dir, "Legacy.cfg");
        try
        {
            File.WriteAllText(legacy, "[Сокращение времени за уровень]\nРубка деревьев = 0.8\nРыбалка = 0\nГорное дело = 1.1\nАлхимия = 0.2\n" +
                "[Общие настройки]\nМаксимальное сокращение времени = 78\n[Шахтные тоннели]\nУскорять удары по породе = true\n" +
                "[Time reduction per level]\nMining = 0.6\n");
            Plugin.Configure(new ConfigFile(legacy, false));
            Plugin.Configure(new ConfigFile(legacy, false));
            Near(Plugin.GetRate(Skill.woodcutting), .8f);
            Near(Plugin.GetRate(Skill.mining), .6f);
            Near(Plugin.GetRate(Skill.fishing), 0);
            Near(Plugin.GetRate(Skill.alchemy), .2f);
            if (!Plugin.TunnelBonus || Plugin.Limit.Value != 78) throw new Exception("Legacy settings");
        }
        finally { File.Delete(legacy); }
        var config = new ConfigFile(Path.Combine(dir,"Check.cfg"), false);
        config.SaveOnConfigSet = false;
        Plugin.Configure(config);
        if (!Plugin.Limit.Description.Description.StartsWith(CheckText.Pick("Maximum reduction", "Предел сокращения")))
            throw new Exception("Limit localization");
        if (Plugin.TunnelBonus || config.Count != 6 || Plugin.Limit.Value != 90) throw new Exception("Defaults");
        var pi = Empty<PlayerInteract>();
        pi.player = Empty<Player>();
        pi.player.levels = Empty<UnitSkills>();
        pi.player.levels.skills = new List<UnitSkills.Skill>();
        var resource = Empty<Interactable_Resource>();
        pi.interactingObject = resource;
        foreach (Skill skill in new [] {Skill.woodcutting, Skill.fishing, Skill.mining, Skill.alchemy})
        {
            Near(Plugin.GetRate(skill), .5f);
            var entry = Empty<UnitSkills.Skill>();
            entry.skillType = skill;
            entry.xp = SkillsHandler.GetXpRequiredForLevel(100);
            pi.player.levels.skills.Add(entry);
            resource.requiredSkill = skill;
            resource.interactTime = skill == Skill.fishing ? 5f : 1.5f;
            pi.interactTimer = 0;
            bool start;
            Gathering.Prefix(pi, out start);
            pi.interactTimer = skill == Skill.fishing ? 5f : skill == Skill.mining ? 1.5f : 1.2f;
            pi.interactDelay = skill == Skill.fishing ? 5f : .75f;
            float time = pi.interactTimer, delay = pi.interactDelay;
            Gathering.Postfix(pi, resource, start);
            Gathering.Prefix(pi, out start);
            Gathering.Postfix(pi, resource, start);
            Near(pi.interactTimer, time * .505f);
            Near(pi.interactDelay, delay * .505f);
        }
        Near(Plugin.GetRate(Skill.none), 0);
        const string section = "Time reduction per level";
        var data = new System.Xml.XmlDocument();
        data.Load(xml);
        int herbs = 0, extras = 0;
        foreach (System.Xml.XmlElement node in data.SelectNodes("/harvestables/harvestable"))
        {
            Skill skill = (Skill)Enum.Parse(typeof(Skill), node.GetAttribute("skill"), true);
            if (skill != Skill.alchemy && skill != Skill.none && skill != Skill.tailoring) continue;
            resource.requiredSkill = skill;
            resource.typeId = int.Parse(node.GetAttribute("typeid"));
            float duration = int.Parse(node.GetAttribute("harvesttime")) / 1000f;
            resource.interactTime = pi.interactTimer = pi.interactDelay = duration;
            bool extra = skill == Skill.none && (node.GetAttribute("actionname") == "Harvest" ||
                                                node.GetAttribute("name") == "Soothing Mallow");
            if (extra) extras++;
            if (skill == Skill.alchemy) herbs++;
            Gathering.Postfix(pi, resource, true);
            float expected = skill == Skill.alchemy || extra ? duration * .505f : duration;
            Near(pi.interactTimer, expected);
            Near(pi.interactDelay, expected);
            if (resource.requiredSkill != skill) throw new Exception("Changed required skill");
        }
        if (herbs == 0 || extras != 12) throw new Exception("Review harvestable list");
        Console.WriteLine("Alchemy nodes: {0}, additional harvests: {1}", herbs, extras);
        resource.typeId = 64;
        resource.requiredSkill = Skill.none;
        resource.interactTime = pi.interactTimer = pi.interactDelay = 1;
        var alchemy = config.Bind(section, "Alchemy", .5f);
        alchemy.Value = 0;
        Gathering.Postfix(pi, resource, true);
        Near(pi.interactTimer, 1);
        alchemy.Value = 2;
        Gathering.Postfix(pi, resource, true);
        Near(pi.interactTimer, .1f);
        Near(pi.interactDelay, .1f);
        config.Bind(section, "Fishing", .5f).Value = 0;
        config.Bind(section, "Woodcutting", .5f).Value = .8f;
        Near(Plugin.GetRate(Skill.woodcutting), .8f);
        Near(Plugin.GetRate(Skill.mining), .5f);
        resource.requiredSkill = Skill.fishing;
        pi.interactTimer = pi.interactDelay = 5;
        Gathering.Postfix(pi, resource, true);
        Near(pi.interactTimer, 5);
        Near(pi.interactDelay, 5);
        if (typeof(PlayerInteract).GetMethod("AttemptStartInteract",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null,
            new Type[] {typeof(object),typeof(Action),typeof(string)}, null) == null)
            throw new Exception("Missing patch target");
        pi.interactingObject = Empty<Interactable_MiningTunnelRock>();
        pi.interactingObject.interactTime = 2;
        pi.interactTimer = pi.interactDelay = 2;
        Gathering.Postfix(pi, pi.interactingObject, true);
        Near(pi.interactTimer, 2);
        config.Bind("Mining tunnels","Speed up rock strikes",false).Value = true;
        Gathering.Postfix(pi, pi.interactingObject, true);
        Near(pi.interactTimer, 1.01f);
        pi.interactingObject = resource;
        resource.requiredSkill = Skill.woodcutting;
        resource.interactTime = 1.5f;
        config.Bind(section, "Woodcutting", .5f).Value = .9f;
        pi.interactTimer = 1.2f;
        pi.interactDelay = .8f;
        Gathering.Postfix(pi, resource, true);
        Near(pi.interactTimer, .15f);
        Near(pi.interactDelay, .1f);
        Near(resource.interactTime, 1.5f);
        float t = 5, d = 5;
        Gathering.Scale(ref t, ref d, 5, 1, .5f);
        Near(t, 5);
        Gathering.Scale(ref t, ref d, 5, 100, 2f);
        Near(t, .5f);
        Near(d, .5f);
        Plugin.Limit.Value = 80;
        t = 1.5f;
        d = .75f;
        Gathering.Scale(ref t, ref d, 1.5f, 100, 1f);
        Near(t, .3f);
        Near(d, .15f);
        Console.WriteLine("GatheringSpeed checks passed");
    }
}

