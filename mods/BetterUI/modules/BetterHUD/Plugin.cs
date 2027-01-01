using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using LUI;
using UnityEngine;

namespace BetterHUD
{
    public struct Layout
    {
        public readonly float BuffScale, CastScale, BuffY, CastOffset;

        public Layout(int rows, int buffs, int cast, int panelGap, int castGap)
        {
            BuffScale = buffs / 100f;
            CastScale = cast / 100f;
            // Slots start at 5, with a small border above the last row.
            float bottom = rows * 50 + 7 + panelGap;
            BuffY = bottom + 25 * BuffScale;
            // The glow starts at 105 and the frame at 110 inside ActionTimer.
            CastOffset = bottom + 50 * BuffScale + castGap - 105 * CastScale;
        }

        public float BuffX(int index, int count)
        {
            return (index - (count - 1) * 0.5f) * 55 * BuffScale;
        }
    }

    [BepInDependency("cursebreaker.modlocalization", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin("cursebreaker.betterhud", "BetterHUD", "1.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private ConfigEntry<int> buffs, cast, panelGap, castGap, autoCastLift;
        private FieldInfo timerField;

        private ConfigEntry<int> Setting(string key, int value, int min, int max, string help)
        {
            return Config.Bind("Layout", key, value,
                new ConfigDescription(help, new AcceptableValueRange<int>(min, max)));
        }

        private void Awake()
        {
            buffs = Setting("BuffScalePercent", 85, 50, 125, Loc.Get("EffectSizeHelp", "Size of the lower effect icons as a percentage."));
            cast = Setting("CastScalePercent", 75, 30, 125, Loc.Get("BarSizeHelp", "Size of the bar, name and timer as a percentage."));
            panelGap = Setting("PanelGap", 22, 0, 100, Loc.Get("IconGapHelp", "Gap between icons and panel in UI units."));
            castGap = Setting("CastGap", 6, 0, 100, Loc.Get("BarGapHelp", "Gap between bar and icons in UI units."));
            autoCastLift = Setting("AutoCastLift", 40, 0, 100, Loc.Get("AutocastHelp", "Raise the player's autocast icon by this many UI units. Set to 0 for the original height."));
            timerField = typeof(UI_HUD).GetField("container_actionTimer",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (timerField == null || timerField.FieldType != typeof(LUIRect))
            {
                Logger.LogWarning("ActionTimer unavailable. Better HUD disabled.");
                enabled = false;
                return;
            }
            Logger.LogInfo("Better HUD enabled");
        }

        // Run after UI_Buffs.Update has positioned the icons for the current frame.
        private void LateUpdate()
        {
            PositionAutoCast(autoCastLift.Value);
            var bar = UI_ActionBar.instance;
            var hud = UI_HUD.instance;
            if (bar == null || hud == null || bar.rows < 1) return;
            var layout = new Layout(bar.rows, buffs.Value, cast.Value, panelGap.Value, castGap.Value);
            var timer = (LUIRect)timerField.GetValue(hud);
            if (timer != null && timer.rectTransform != null)
            {
                var rect = timer.rectTransform;
                // This container stretches across the canvas. Scale around bottom center.
                var pivot = new Vector2(0.5f, 0);
                if (rect.pivot != pivot) rect.pivot = pivot;
                Place(rect, 0, layout.CastOffset, layout.CastScale);
            }

            var ui = UI_Buffs.instance;
            if (ui == null || ui.buffs == null) return;
            int count = 0;
            foreach (var buff in ui.buffs)
                if (Visible(buff)) count++;
            int index = 0;
            foreach (var buff in ui.buffs)
                if (Visible(buff))
                    Place(buff.container.rectTransform, layout.BuffX(index++, count), layout.BuffY, layout.BuffScale);
        }

        private static void PositionAutoCast(int lift)
        {
            var ui = UI_UnitSelectedAbility.instance;
            var player = Player.instance;
            if (ui == null || ui.selectedAbilities == null || player == null) return;
            foreach (var item in ui.selectedAbilities)
            {
                if (item == null || item.target != player || item.container == null) continue;
                var root = item.container.rectTransform;
                if (root == null) continue;
                // The game projects the root into screen space every frame.
                // Both the circular mask (including the icon) and frame start at y = 0.
                for (int i = 0; i < root.childCount; i++)
                {
                    var part = root.GetChild(i) as RectTransform;
                    if (part == null) continue;
                    var pos = part.anchoredPosition;
                    if (pos.y != lift) part.anchoredPosition = new Vector2(pos.x, lift);
                }
            }
        }

        private static bool Visible(UI_Buffs.Buff buff)
        {
            return buff != null && buff.drawAtBottom && buff.container != null &&
                buff.container.rectTransform != null && buff.container.rectTransform.gameObject.activeSelf;
        }

        private static void Place(RectTransform rect, float x, float y, float scale)
        {
            var size = new Vector3(scale, scale, 1);
            var position = new Vector2(x, y);
            if (rect.localScale != size) rect.localScale = size;
            if (rect.anchoredPosition != position) rect.anchoredPosition = position;
        }
    }
}
