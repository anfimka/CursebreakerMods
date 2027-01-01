using System.Collections.Generic;
using System.Reflection;
using Assets.Scripts.UI;
using HarmonyLib;
using UnityEngine;

namespace KeepInventory
{
    [HarmonyPatch(typeof(RespawnPointHandler))]
    internal static class DeathMarker
    {
        private const float Radius = 5f;
        private static readonly FieldInfo Icons = AccessTools.Field(typeof(UI_HUDIcons), "icons");

        // Both respawn and save loading set the new position and timer before this call.
        [HarmonyPrefix, HarmonyPatch("CreateDeathLocationIcon")]
        internal static void BeforeCreate()
        {
            RemoveMarkers(UI_HUDIcons.instance);
        }

        [HarmonyPostfix, HarmonyPatch("Update")]
        internal static void AfterUpdate(RespawnPointHandler __instance)
        {
            if (__instance.showDeathLocationTimer <= 0) return;
            var player = Player.instance;
            if (player == null || player.dead || UI_HUDIcons.instance == null) return;
            CheckArrival(__instance, player.transform.position);
        }

        internal static void CheckArrival(RespawnPointHandler state, Vector3 position)
        {
            if (!Reached(position, state.showDeathLocationPosition)) return;

            RemoveMarkers(UI_HUDIcons.instance);
            state.showDeathLocationTimer = 0;
        }

        internal static bool Reached(Vector3 player, Vector3 marker)
        {
            // PlayerHealth.PlayerRespawn places the icon above the player's feet.
            marker.y -= 1.5f;
            return (player - marker).sqrMagnitude <= Radius * Radius;
        }

        private static void DestroyAnchor(Transform anchor)
        {
            if (anchor.gameObject.name == "DeathLocation") Object.Destroy(anchor.gameObject);
        }

        internal static void RemoveMarkers(UI_HUDIcons hud)
        {
            // Native removal destroys the widget but can leave its entry and anchor in the HUD.
            var icons = (List<UI_HUDIcons.Icon>)Icons.GetValue(hud);
            for (int i = icons.Count - 1; i >= 0; --i)
            {
                var icon = icons[i];
                if (icon.name != "DeathLocation") continue;
                icons.RemoveAt(i);
                if (icon.container != null) icon.container.Destroy();
                if (icon.target != null)
                    DestroyAnchor(icon.target);
            }
        }
    }
}
