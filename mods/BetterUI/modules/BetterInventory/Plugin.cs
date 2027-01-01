using System;
using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using LUI;
using UnityEngine;
using UnityEngine.UI;
using Equipment = UI_BottomRightTabs_Equipment;
using Stat = StatsHandler.StatType;

namespace BetterInventory
{
    // All coordinates are in canvas units, measured from the top left.
    public static class Layout
    {
        public const int Width = 728, Height = 420, RowHeight = 32;
        public const int Column = 342, LabelX = 31, ValueX = 282;
        public const int LabelWidth = ValueX - LabelX - 5, ValueWidth = Column - ValueX - 4;

        public struct Spot
        {
            public readonly int X, Y;
            public Spot(int x, int y) { X = x; Y = y; }
        }

        public static readonly Dictionary<Stat, Spot> Cells = Build();

        private static Dictionary<Stat, Spot> Build()
        {
            var cells = new Dictionary<Stat, Spot>();
            Add(cells, 14, 18, Stat.accuracyPhysical, Stat.accuracyMagical, Stat.accuracyRanged);
            Add(cells, 14, 146, Stat.damagePhysical, Stat.damageMagical, Stat.damageRanged, Stat.critical);
            Add(cells, 14, 306, Stat.DamageVsUndead, Stat.DamageVsBeasts, Stat.CritterSlaying);

            Add(cells, 372, 18, Stat.health, Stat.healthregen, Stat.mana, Stat.manaregen, Stat.power);
            Add(cells, 372, 194, Stat.resistancePhysical, Stat.resistanceRanged, Stat.resistanceMagical);
            Add(cells, 372, 306, Stat.healing, Stat.movementSpeed, Stat.harvestingSpeedWoodcutting);
            return cells;
        }

        private static void Add(Dictionary<Stat, Spot> cells, int x, int y, params Stat[] group)
        {
            foreach (var stat in group)
            {
                cells.Add(stat, new Spot(x, y));
                y += RowHeight;
            }
        }
    }

    [BepInDependency("cursebreaker.modlocalization", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Id, "BetterInventory", "1.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "cursebreaker.betterinventory";
        private static BepInEx.Logging.ManualLogSource log;
        private static bool reported;
        private static Equipment.Stat hovered;
        private static bool keyboard;
        private LUI_Image popup;
        private LUI_Text body;
        private string previous;
        private float refreshAt;
        private static int generation;
        private int displayed;

        private static void BindTooltip(Equipment.Stat row)
        {
            object[] args = {row};
            row.button.AddMouseHover(Enter, args, Leave, args);
            var nav = row.button.navItem;
            if (nav == null) return;
            nav.selectAction = SelectRow;
            nav.selectVars = args;
            nav.deselectAction = Leave;
            nav.deselectVars = args;
        }

        private static void Enter(object[] args)
        {
            hovered = (Equipment.Stat)args[0];
            keyboard = false;
            ++generation;
        }

        private static void SelectRow(object[] args)
        {
            Enter(args);
            keyboard = true;
        }

        private static void Leave(object[] args)
        {
            if (hovered == args[0]) hovered = null;
        }

        private void OnDisable() { HideTooltip(); }

        private void HideTooltip()
        {
            hovered = null;
            if (popup != null && popup.spawnedObject != null) popup.Destroy();
            popup = null;
            body = null;
            previous = null;
        }

        private void LateUpdate()
        {
            if (hovered == null && popup == null) return;
            try
            {
                var row = hovered;
                var player = Player.instance;
                if (row == null || player == null || row.button.spawnedObject == null ||
                    !row.button.spawnedObject.activeInHierarchy || Equipment.instance == null || !Equipment.instance.active)
                {
                    HideTooltip();
                    return;
                }
                if (popup == null || popup.spawnedObject == null)
                {
                    popup = LUI_Core.instance.AddImage("Common/MouseHoverBackground",
                        Position.topLeft, Position.topLeft, Vector2.zero, new Vector2(358, 60), null, false);
                    body = LUI_Core.AddText(16, TextAnchor.UpperLeft, Position.topLeft, Position.topLeft,
                        new Vector2(14, -11), new Vector2(330, 60), popup.GetParentTransform(), "");
                    body.text.supportRichText = true;
                    body.text.horizontalOverflow = HorizontalWrapMode.Wrap;
                    body.text.raycastTarget = false;
                    previous = null;
                }
                if (previous == null || displayed != generation || Time.unscaledTime >= refreshAt)
                {
                    refreshAt = Time.unscaledTime + .25f;
                    displayed = generation;
                    string message = "<color=#EBD39B>" + row.text_stat.GetText() + "</color>\n" +
                        Details.Read(player, row.statType).Describe(row.statType);
                    if (message != previous)
                    {
                        body.SetText(message);
                        float h = Mathf.Ceil(body.GetPreferredHeight()) + 3;
                        body.SetSize(330, h);
                        popup.SetSize(358, h + 22);
                        previous = message;
                    }
                }
                if (keyboard)
                {
                    popup.SetAbsolutePosition(row.button.GetAbsolutePosition());
                    popup.SetPosition(popup.GetPosition() + new Vector2(0, -Layout.RowHeight - 4));
                }
                else
                {
                    popup.FollowCursor(new Vector2(24, 0));
                    var pos = popup.GetPosition();
                    if (pos.x + popup.GetSize().x > CBUI.instance.canvasRect.rect.width)
                        popup.SetPosition(pos.x - popup.GetSize().x - 48, pos.y);
                }
                popup.ClampRectToScreen();
                popup.BringToFront();
            }
            catch (Exception ex) { HideTooltip(); log.LogError(ex); }
        }

        private void Awake()
        {
            log = Logger;
            var harmony = new Harmony(Id);
            try
            {
                var postfix = new HarmonyMethod(typeof(Plugin), "Arrange");
                postfix.priority = Priority.Last;
                harmony.Patch(AccessTools.DeclaredMethod(typeof(Equipment), "Draw"), postfix: postfix);
                Logger.LogInfo("Equipment layout enabled");
            }
            catch (Exception e)
            {
                harmony.UnpatchSelf();
                Logger.LogError(e);
            }
        }

        // ToolSlots changes the original scroll height. Only its contents move here.
        private static void Arrange(Equipment __instance, LUIRect ___container_stats, LUI_ScrollView ___scrollview_stats)
        {
            try
            {
                var content = (RectTransform)___scrollview_stats.GetContentTransform();
                var icons = new Dictionary<Stat, Image>();
                foreach (var row in __instance.stats)
                {
                    if (!Layout.Cells.ContainsKey(row.statType))
                        throw new InvalidOperationException("Unknown stat " + row.statType);
                    // AddStat creates the icon immediately before the label, but does not store it.
                    var label = row.text_stat.rectTransform;
                    int index = label.GetSiblingIndex();
                    if (index < 1 || label.parent != content || row.button.rectTransform.parent != content ||
                        row.text_statValue.rectTransform.parent != content)
                        throw new InvalidOperationException("Unexpected stat hierarchy");
                    var icon = content.GetChild(index - 1).GetComponent<Image>();
                    if (icon == null) throw new InvalidOperationException("Missing stat icon " + row.statType);
                    icons.Add(row.statType, icon);
                }
                if (icons.Count == 0) return;

                // The shared tab background also hosts the inventory, skills and other tabs.
                // Keep the extension inside the lifetime of the equipment-only stats container.
                var panel = LUI_Core.instance.AddImage("DefaultUI/DefaultWindowBackground",
                    Position.topRight, Position.topLeft, Vector2.zero, new Vector2(Layout.Width, Layout.Height),
                    ___container_stats.GetParentTransform(), true);
                float canvas = CBUI.instance.canvasRect.rect.width;
                if (canvas > 260 && canvas < Layout.Width + 260)
                {
                    float scale = (canvas - 260) / Layout.Width;
                    panel.rectTransform.localScale = new Vector3(scale, scale, 1);
                    panel.SetPosition(0, -(1 - scale) * Layout.Height / 2);
                }

                var line = new GameObject("Column divider", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                line.rectTransform.SetParent(panel.rectTransform, false);
                line.raycastTarget = false;
                line.color = new Color(.8f, .74f, .56f, .22f);
                Box(line.rectTransform, Layout.Width / 2, 16, 1, Layout.Height - 32);

                content.SetParent(panel.rectTransform, false);
                Box(content, 0, 0, Layout.Width, Layout.Height);
                foreach (var row in __instance.stats)
                {
                    var p = Layout.Cells[row.statType];
                    var icon = icons[row.statType];
                    Box(row.button.rectTransform, p.X, p.Y, Layout.Column, Layout.RowHeight);
                    Box(icon.rectTransform, p.X + 3, p.Y + 5, 22, 22);
                    icon.raycastTarget = false;
                    Format(row.text_stat.text, p.X + Layout.LabelX, p.Y, Layout.LabelWidth, TextAnchor.MiddleLeft, 16);
                    Format(row.text_statValue.text, p.X + Layout.ValueX, p.Y, Layout.ValueWidth, TextAnchor.MiddleRight, 20);
                    BindTooltip(row);
                }
                ___scrollview_stats.SetActive(false);
                if (!reported)
                {
                    log.LogInfo("Equipment stats arranged: " + icons.Count);
                    reported = true;
                }
            }
            catch (Exception e) { log.LogError(e); }
        }

        private static void Box(RectTransform r, int x, int y, int width, int height)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(width, height);
        }

        private static void Format(Text text, int x, int y, int width, TextAnchor alignment, int max)
        {
            Box(text.rectTransform, x, y, width, Layout.RowHeight);
            text.raycastTarget = false;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextMinSize = 11;
            text.resizeTextMaxSize = max;
            text.resizeTextForBestFit = true;
        }
    }
}
