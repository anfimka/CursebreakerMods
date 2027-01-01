using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using BepInEx;
using HarmonyLib;
using LUI;
using UnityEngine;
using Ability = AbilityHandler.Ability;

namespace BetterTraitTooltips
{
    [BepInDependency("cursebreaker.modlocalization", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Id, "BetterTraitTooltips", "1.1.0")]
    [BepInDependency("cursebreaker.betterabilitytooltips", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "cursebreaker.bettertraittooltips";
        private static Plugin instance;
        private static bool warned;
        private static UI_TraitTooltips owner;
        private static int current;
        private static bool shift;
        private static float refresh;
        private static Sheet shown = new Sheet(), next = new Sheet();

        private void Awake()
        {
            instance = this;
            var harmony = new Harmony(Id);
            try
            {
                // Pick up external duration modifiers even when registered after startup.
                var type = Type.GetType("BetterAbilityTooltips.Duration, BetterAbilityTooltips", false);
                var method = type == null ? null : AccessTools.DeclaredMethod(type, "Seconds", new[] {typeof(Player), typeof(Ability)});
                if (method != null)
                {
                    var seconds = (Func<Player, Ability, float>)Delegate.CreateDelegate(typeof(Func<Player, Ability, float>), method);
                    Duration.Resolver = (p, a, original) => seconds(p, a);
                }
                var tooltip = AccessTools.DeclaredMethod(typeof(UI_TraitTooltips), "Tooltip", new[] {typeof(int), typeof(LUI_Image)});
                harmony.Patch(tooltip, transpiler: new HarmonyMethod(typeof(Plugin), "InsertRows"));
                Logger.LogInfo("Trait details and Left Shift formulas enabled");
            }
            catch (Exception ex) { harmony.UnpatchSelf(); Logger.LogError(ex); }
        }

        internal static void Warn(Exception ex)
        {
            if (warned || instance == null) return;
            warned = true;
            instance.Logger.LogWarning(ex);
        }

        // Keep the native measurement intact for WiderTooltips, in either patch order.
        internal static IEnumerable<CodeInstruction> InsertRows(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            int i = code.FindIndex(c => c.opcode == OpCodes.Ldc_R4 && Equals(c.operand, 140f));
            if (i < 5 || i + 4 >= code.Count || code[i+1].opcode != OpCodes.Ldloc_S ||
                code[i-2].opcode != OpCodes.Ldloc_1 || code[i+3].opcode != OpCodes.Add ||
                !code[i+4].Calls(AccessTools.Method(typeof(LUIRect), "SetSize", new[] {typeof(float), typeof(float)})))
                throw new InvalidOperationException("Unexpected trait tooltip sizing");
            code.InsertRange(i+4, new[] {
                new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1),
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(UI_TraitTooltips), "image_bg")),
                new CodeInstruction(OpCodes.Ldloc_1), new CodeInstruction(OpCodes.Ldloc_S, code[i+1].operand),
                new CodeInstruction(OpCodes.Call, typeof(Plugin).GetMethod("Draw"))
            });
            return code;
        }

        public static float Draw(float original, UI_TraitTooltips ui, int id, LUI_Image bg, int width, LUI_Text text)
        {
            owner = null;
            try
            {
                var trait = Traits.instance.GetTemplate(id);
                if (trait == null) return original;
                shown.Read(id, trait, Player.instance);
                if (shown.Count == 0) return original;
                shift = Input.GetKey(KeyCode.LeftShift);
                string body = Format(text.text.text, shown, shift);
                if (body != text.text.text) text.SetText(body);
                float height = text.GetPreferredHeight();
                float offset = 0;
                foreach (var line in shown) offset += Row(bg, width, offset, line);
                offset += 6;
                text.SetSize(width - 20, height);
                text.SetPosition(10, -130 - offset);

                current = id;
                owner = ui;
                refresh = Time.unscaledTime + .25f;
                return 140 + height + offset;
            }
            catch (Exception ex) { Warn(ex); return original; }
        }

        // The text setter can already have translated the description, while the
        // template still contains English. Keep the actual rendered cost suffix.
        internal static string Format(string body, Sheet sheet, bool expanded)
        {
            body = RemoveRepeatedEffects(body, sheet.TraitId);
            if (sheet.Description != null)
            {
                int price = body.LastIndexOf("<color=yellow>", StringComparison.OrdinalIgnoreCase);
                body = sheet.Description + (price < 0 ? "" : "\n\n" + body.Substring(price));
            }
            if (sheet.Note != null)
                body += "\n\n<color=#E4C888>" + (expanded ? sheet.Note : Loc.Get("LeftShiftForDetails", "Left Shift for details")) + "</color>";
            return body;
        }

        // Only strip the known trailing effect blocks. Recipes, furniture and
        // instructions for using cotton carry information absent from the rows.
        private static string RemoveRepeatedEffects(string body, int id)
        {
            bool tier = id >= 30 && id <= 53;
            if (!tier && id != 3 && id != 9 && !(id >= 12 && id <= 24) &&
                id != 103 && id != 282 && id != 284 && id != 285 && id != 286) return body;

            const string green = "<color=green>", end = "</color>";
            const StringComparison comparison = StringComparison.OrdinalIgnoreCase;
            int price = body.LastIndexOf("<color=yellow>", comparison);
            string text = (price < 0 ? body : body.Substring(0, price)).TrimEnd();
            int count = tier && id != 31 && id != 33 && id != 41 && id != 43 && id != 45 && id != 53 ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                int start = text.LastIndexOf(green, comparison);
                if (start < 0 || text.IndexOf(end, start, comparison) != text.Length - end.Length)
                    return body;
                text = text.Substring(0, start).TrimEnd();
            }
            return price < 0 ? text : text + (text.Length == 0 ? "" : "\n\n") + body.Substring(price);
        }

        private static float Row(LUI_Image bg, int width, float offset, Line line)
        {
            float y = -125 - offset;
            var anchor = Position.topLeft;
            var parent = bg.GetParentTransform();
            float span = Math.Max(42, line.Value.Length * 8);
            float left = width - 12 - span;
            var label = LUI_Core.AddText(14, TextAnchor.MiddleLeft, anchor, anchor,
                new Vector2(40,y), new Vector2(left - 44,25), parent, line.Label);
            label.text.resizeTextForBestFit = false;
            label.text.horizontalOverflow = HorizontalWrapMode.Wrap;
            float height = Math.Max(25, label.GetPreferredHeight() + 2);
            label.SetSize(left - 44, height);
            LUI_Core.instance.AddImage(line.Icon, anchor, anchor, new Vector2(10,y - (height - 25) / 2),
                new Vector2(25,25), parent, false);
            var value = LUI_Core.AddText(14, TextAnchor.MiddleRight, anchor, anchor,
                new Vector2(left,y), new Vector2(span,height), parent, line.Value);
            label.text.raycastTarget = value.text.raycastTarget = false;
            value.text.resizeTextMinSize = 10;
            value.text.resizeTextMaxSize = 14;
            value.text.resizeTextForBestFit = true;
            return height;
        }
        private void LateUpdate()
        {
            if (owner == null || !owner.active) { owner = null; return; }
            try
            {
                bool redraw = shown.Note != null && shift != Input.GetKey(KeyCode.LeftShift);
                if (!redraw && shown.Dynamic && Time.unscaledTime >= refresh)
                {
                    refresh = Time.unscaledTime + .25f;
                    next.Read(current, Traits.instance.GetTemplate(current), Player.instance);
                    redraw = !shown.Same(next);
                }
                if (redraw) owner.Tooltip(current, owner.hoveringTargetImage);
            }
            catch (Exception ex) { owner = null; Warn(ex); }
        }
    }
}
