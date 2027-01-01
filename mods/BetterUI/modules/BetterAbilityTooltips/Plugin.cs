using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using BepInEx;
using HarmonyLib;
using LUI;
using UnityEngine;
using Ability = AbilityHandler.Ability;

namespace BetterAbilityTooltips
{
    [BepInDependency("cursebreaker.modlocalization", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Id, "BetterAbilityTooltips", "1.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "cursebreaker.betterabilitytooltips";
        private static Plugin instance;
        private static bool warned;
        private static UI_AbilityTooltips owner;
        private static Ability current;
        private static readonly Preview lines = new Preview();
        private static readonly List<LUI_Text> values = new List<LUI_Text>();
        private static readonly List<string> labels = new List<string>();
        private static float refreshAt;
        private static string meditationNote;

        private void Awake()
        {
            instance = this;
            var harmony = new Harmony(Id);
            try
            {
                var method = AccessTools.DeclaredMethod(typeof(UI_AbilityTooltips), "ItemTooltip",
                    new[] { typeof(int), typeof(LUI_Image) });
                harmony.Patch(method, transpiler: new HarmonyMethod(typeof(Plugin), "InsertRows"));
                Logger.LogInfo("Ability damage, duration and effect details enabled");
            }
            catch (Exception ex)
            {
                harmony.UnpatchSelf();
                Logger.LogError(ex);
            }
        }

        internal static void Warn(Exception ex)
        {
            if (warned || instance == null) return;
            warned = true;
            instance.Logger.LogWarning(ex);
        }

        // Extend the vanilla row count before ingredients, description, Shift lore and final sizing.
        private static IEnumerable<CodeInstruction> InsertRows(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var ingredients = AccessTools.Field(typeof(Ability), "spellIngredients");
            int index = code.FindIndex(i => i.LoadsField(ingredients)) - 1;
            if (index < 2 || code[index].opcode != OpCodes.Ldloc_0 ||
                code[index-1].opcode != OpCodes.Stloc_2 || code[index].labels.Count != 0)
                throw new InvalidOperationException("Unexpected ability tooltip layout");
            Insert(code, index, "AddRows");

            // Branches that skip the native cooldown must also visit the Homecoming row.
            int cast = code.FindIndex(i => i.opcode == OpCodes.Ldstr && Equals(i.operand, "Common/Hourglass")) - 1;
            if (cast < 0 || code[cast].opcode != OpCodes.Ldsfld || cast >= index)
                throw new InvalidOperationException("Missing cast time row");
            // The game's "Duration" row is attackTime. The effect has its own row.
            for (int i = cast; i < index; i++)
            {
                if (code[i].opcode != OpCodes.Ldstr) continue;
                if (Equals(code[i].operand, "Duration")) code[i].operand = Loc.Get("CastTime", "Cast time");
            }
            foreach (var instruction in code)
            {
                if (instruction.opcode != OpCodes.Ldstr) continue;
                if (Equals(instruction.operand, "s")) instruction.operand = Loc.Get("SecondsSuffix", " s");
                if (Equals(instruction.operand, "0s")) instruction.operand = "0" + Loc.Get("SecondsSuffix", " s");
            }
            Insert(code, cast, "BeforeCast");
            var lore = AccessTools.Field(typeof(Ability), "loredescription");
            int note = code.FindIndex(i => i.LoadsField(lore)) - 1;
            if (note <= index || code[note].opcode != OpCodes.Ldloc_0)
                throw new InvalidOperationException("Missing ability lore");
            Insert(code, note, "BeforeLore");
            var description = AccessTools.Field(typeof(Ability), "description");
            foreach (var instruction in code)
            {
                if (!instruction.LoadsField(description)) continue;
                instruction.opcode = OpCodes.Call;
                instruction.operand = typeof(Descriptions).GetMethod("For");
            }
            return code;
        }

        private static void Insert(List<CodeInstruction> code, int index, string method)
        {
            var start = new CodeInstruction(OpCodes.Ldarg_0);
            start.labels.AddRange(code[index].labels);
            code[index].labels.Clear();
            code.InsertRange(index, new[] {
                start,
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(UI_AbilityTooltips), "image_bg")),
                new CodeInstruction(OpCodes.Ldloc_0),
                new CodeInstruction(OpCodes.Ldloc_1),
                new CodeInstruction(OpCodes.Ldloc_2),
                new CodeInstruction(OpCodes.Call, typeof(Plugin).GetMethod(method)),
                new CodeInstruction(OpCodes.Stloc_2)
            });
        }

        // A separate text element keeps the original lore available to the translator.
        public static int BeforeLore(UI_AbilityTooltips ui, LUI_Image bg, Ability ability, int width, int row)
        {
            if (ability.abilityId != 152 || !Input.GetKey(KeyCode.LeftShift)) return row;
            try
            {
                meditationNote = Preview.MeditationNote(Player.instance);
                var anchor = Position.topLeft;
                var text = LUI_Core.AddText(16, TextAnchor.UpperCenter, anchor, anchor,
                    new Vector2(10, -35 - 25 * row), new Vector2(width - 20, 150), bg.GetParentTransform(),
                    "<color=#E4C888>" + meditationNote + "</color>");
                text.text.raycastTarget = false;
                float height = text.GetPreferredHeight();
                text.SetSize(width - 20, height);
                return row + (int)Math.Ceiling(height / 25);
            }
            catch (Exception ex) { Warn(ex); return row; }
        }

        public static int BeforeCast(UI_AbilityTooltips ui, LUI_Image bg, Ability ability, int width, int row)
        {
            Clear();
            return ability.abilityId == 103 ? Draw(ui, bg, ability, width, row) : row;
        }

        public static int AddRows(UI_AbilityTooltips ui, LUI_Image bg, Ability ability, int width, int row)
        {
            return ability.abilityId == 103 ? row : Draw(ui, bg, ability, width, row);
        }

        private static int Draw(UI_AbilityTooltips ui, LUI_Image bg, Ability ability, int width, int row)
        {
            try
            {
                var player = Player.instance;
                if (player == null) return row;
                lines.Read(player, ability);
                foreach (var line in lines)
                {
                    bool mana = ability.abilityId == 152 && line.Label == Preview.ManaLabel;
                    if (mana) row = Math.Max(3, row);
                    values.Add(Row(bg, width, row, line.Icon, line.Label, line.Value, mana));
                    labels.Add(line.Label);
                    row++;
                }
                if (values.Count > 0 || Duration.Resolver != null)
                {
                    owner = ui;
                    current = ability;
                    refreshAt = Time.unscaledTime + .25f;
                }
            }
            catch (Exception ex) { Clear(); Warn(ex); }
            return row;
        }

        // Native values start at x=120 and span 50 at the default width of 250.
        internal static float ValueLeft(int width, string value, out float valueWidth)
        {
            valueWidth = Math.Max(36, value.Length * 8);
            return width - 80 - valueWidth;
        }

        private static LUI_Text Row(LUI_Image bg, int width, int row, string icon, string label, string value, bool mana)
        {
            float y = -35 - 25 * row;
            // At 250 px the full rate with units needs the space below the spell icon.
            if (mana && width < 345) y -= 6;
            var anchor = Position.topLeft;
            var parent = bg.GetParentTransform();
            LUI_Core.instance.AddImage(icon, anchor, anchor, new Vector2(10, y), new Vector2(25, 25), parent, false);
            float valueWidth;
            float left = ValueLeft(width, value, out valueWidth);
            if (mana && width < 345) left = width - 12 - valueWidth;
            var key = LUI_Core.AddText(14, TextAnchor.MiddleLeft, anchor, anchor,
                new Vector2(40, y), new Vector2(left - 44, 25), parent, label);
            var number = LUI_Core.AddText(14, TextAnchor.MiddleRight, anchor, anchor,
                new Vector2(left, y), new Vector2(valueWidth, 25), parent, value);
            key.text.raycastTarget = number.text.raycastTarget = false;
            key.text.resizeTextMinSize = 10;
            key.text.resizeTextMaxSize = 14;
            key.text.resizeTextForBestFit = true;
            number.text.resizeTextMinSize = 10;
            number.text.resizeTextMaxSize = 14;
            number.text.resizeTextForBestFit = true;
            return number;
        }

        private static void Clear()
        {
            meditationNote = null;
            current = null;
            owner = null;
            values.Clear();
            labels.Clear();
            lines.Clear();
        }

        private void LateUpdate()
        {
            if (current == null) return;
            try
            {
                if (owner == null || !owner.active || owner.currentItemId != current.abilityId || Player.instance == null)
                {
                    Clear();
                    return;
                }
                if (Time.unscaledTime < refreshAt && !(meditationNote != null && Input.GetKeyUp(KeyCode.LeftShift))) return;
                refreshAt = Time.unscaledTime + .25f;
                lines.Read(Player.instance, current);
                if (values.Count != lines.Count || (current.abilityId == 152 &&
                    meditationNote != (Input.GetKey(KeyCode.LeftShift) ? Preview.MeditationNote(Player.instance) : null)))
                {
                    owner.ItemTooltip(current.abilityId, owner.hoveringTargetImage);
                    return;
                }
                for (int i = 0; i < lines.Count; i++)
                {
                    var value = values[i];
                    if (labels[i] != lines[i].Label)
                    {
                        owner.ItemTooltip(current.abilityId, owner.hoveringTargetImage);
                        return;
                    }
                    if (value.spawnedObject != null && value.text.text != lines[i].Value)
                        value.SetText(lines[i].Value);
                }
            }
            catch (Exception ex) { Clear(); Warn(ex); }
        }
    }
}
