using BepInEx;
using HarmonyLib;

[assembly: System.Reflection.AssemblyVersion("1.2.0.0")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Check")]

namespace KeepInventory
{
    [BepInDependency("cursebreaker.modlocalization", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Id, "KeepInventory", "1.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "cursebreaker.KeepInventory";
        private readonly Harmony harmony = new Harmony(Id);

        private void Awake()
        {
            harmony.PatchAll(typeof(Plugin).Assembly);
        }

        private void OnDestroy()
        {
            harmony.UnpatchSelf();
        }
    }

    [HarmonyPatch(typeof(Player), "DropItemsOnDeath")]
    internal static class KeepInventoryPatch
    {
        // The active quest branch handles its own item and returns before ordinary loot loss.
        [HarmonyPrefix]
        internal static bool Prefix()
        {
            var handler = Q71BossPlantHandler.instance;
            return handler != null && handler.active;
        }
    }
}
