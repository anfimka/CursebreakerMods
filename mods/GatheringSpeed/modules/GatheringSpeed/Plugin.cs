using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Skill = SkillsHandler.SkillType;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Check")]
[assembly: System.Reflection.AssemblyVersion("1.3.0.0")]

namespace GatheringSpeed
{
    [BepInDependency("cursebreaker.modlocalization", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Id, "GatheringSpeed", "1.3.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "cursebreaker.GatheringSpeed";
        private static ConfigEntry<float> wood, mining, fishing, alchemy;
        private static ConfigEntry<bool> tunnels;
        internal static ConfigEntry<int> Limit;

        private static ConfigEntry<float> Rate(ConfigFile config, string name)
        {
            return config.Bind("Time reduction per level", name, 0.5f,
                Loc.Get("RateHelp", "Percentage reduction per attempt for each level above the first. Enter 0.5 for 0.5% or 0 to disable."));
        }

        internal static void Configure(ConfigFile config)
        {
            var previous = LegacyConfig.Read(config.ConfigFilePath);
            wood = Rate(config, "Woodcutting");
            mining = Rate(config, "Mining");
            fishing = Rate(config, "Fishing");
            alchemy = config.Bind("Time reduction per level", "Alchemy", 0.5f,
                Loc.Get("AlchemyHelp", "Percentage reduction for gathering herbs, vegetables, grains and eggs per Alchemy level above the first. Enter 0.5 for 0.5% or 0 to disable."));
            Limit = config.Bind("General", "Maximum time reduction", 90,
                new ConfigDescription(Loc.Get("LimitHelp", "Maximum reduction in gathering time as a percentage, including equipment. Applies to all enabled skills."),
                    new AcceptableValueRange<int>(1, 90)));
            tunnels = config.Bind("Mining tunnels", "Speed up rock strikes", false,
                Loc.Get("TunnelHelp", "Apply the Mining bonus to rock strikes in tunnels. The pickaxe bonus still applies."));
            LegacyConfig.Import(previous, wood, mining, fishing, alchemy, Limit, tunnels);
        }

        private void Awake()
        {
            Configure(Config);
            new Harmony(Id).PatchAll(typeof(Plugin).Assembly);
        }

        internal static float GetRate(Skill skill)
        {
            switch (skill)
            {
                case Skill.woodcutting: return wood.Value;
                case Skill.mining: return mining.Value;
                case Skill.fishing: return fishing.Value;
                case Skill.alchemy: return alchemy.Value;
                default: return 0f;
            }
        }

        internal static bool TunnelBonus { get { return tunnels.Value; } }
    }

    [HarmonyPatch(typeof(PlayerInteract), "AttemptStartInteract",
        new Type[] { typeof(object), typeof(Action), typeof(string) })]
    internal static class Gathering
    {
        // A repeated command can return early while the original timer is running.
        internal static void Prefix(PlayerInteract __instance, out bool __state)
        {
            __state = __instance.interactTimer <= 0f;
        }

        // ToolSlots reads the finished timer to time its equipment visuals.
        [HarmonyPriority(Priority.First)]
        internal static void Postfix(PlayerInteract __instance, object __0, bool __state)
        {
            if (!__state || !(__instance.interactTimer > 0f) ||
                !ReferenceEquals(__instance.interactingObject, __0)) return;

            Skill skill;
            var resource = __0 as Interactable_Resource;
            if (!ReferenceEquals(resource, null)) skill = TimingSkill(resource);
            else if (__0 is Interactable_MiningTunnelRock && Plugin.TunnelBonus) skill = Skill.mining;
            else return;

            float rate = Plugin.GetRate(skill);
            if (!(rate > 0f) || float.IsInfinity(rate)) return;
            var progress = __instance.player.levels.GetSkill(skill);
            if (progress == null) return;
            int level = progress.GetLevel();
            Scale(ref __instance.interactTimer, ref __instance.interactDelay,
                __instance.interactingObject.interactTime, level, rate);
        }

        // HarvestableInfo.xml type IDs, independent of translated names and item drops.
        private static Skill TimingSkill(Interactable_Resource resource)
        {
            if (resource.requiredSkill != Skill.none) return resource.requiredSkill;
            switch (resource.typeId)
            {
                case 10: // Barley
                case 61: case 62: case 63: case 64: case 65: case 66: // Vegetables and corn
                case 69: case 70: // Potatoes and cabbage
                case 71: // Eggs
                case 74: // Soothing Mallow
                case 112: // Rye
                    return Skill.alchemy;
                default: return Skill.none;
            }
        }

        internal static void Scale(ref float timer, ref float delay, float baseTime, int level, float rate)
        {
            if (level <= 1 || !(delay > 0f) || !(timer > 0f)) return;
            // The game has already applied woodcutting gear to the active timer.
            float original = baseTime > 0f ? baseTime : timer;
            float minimum = original * (100 - Plugin.Limit.Value) / 100f;
            float remaining = timer * (1f - (level - 1) * rate / 100f);
            float duration = Math.Max(minimum, remaining);
            delay = Math.Min(duration, delay * (duration / timer));
            timer = duration;
        }
    }
}

