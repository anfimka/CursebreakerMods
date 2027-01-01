using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using HarmonyLib;
using LUI;
using UnityEngine;
using Recipe = CraftingHandler.CraftingRecipe;

namespace BetterCraftingUI
{
    [BepInDependency("cursebreaker.modlocalization", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInPlugin(Id, "BetterCraftingUI", "1.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const string Id = "cursebreaker.bettercraftingui";
        private static readonly Color Ready = new Color(.67f, .86f, .62f, 1f);
        private static readonly List<Row> Rows = new List<Row>();
        private static float nextCheck;

        private sealed class Row
        {
            public Recipe Recipe;
            public LUI_Text Name;
            public bool Green;
        }

        private void Awake()
        {
            var harmony = new Harmony(Id);
            try
            {
                var ui = typeof(UI_Crafting);
                harmony.Patch(AccessTools.DeclaredMethod(ui, "Setup"),
                    transpiler: Hook("Layout"));
                harmony.Patch(AccessTools.DeclaredMethod(ui, "RefreshCraftingList"),
                    prefix: Hook("BeginList"), transpiler: Hook("ListLayout"), postfix: Hook("Refresh"));
                harmony.Patch(AccessTools.DeclaredMethod(ui, "Craft", new[] {typeof(object[])}),
                    postfix: Hook("Refresh"));
                harmony.Patch(AccessTools.DeclaredMethod(ui, "Update"), postfix: Hook("CheckInventory"));
                Logger.LogInfo("Crafting layout and recipe highlights enabled");
            }
            catch (Exception ex)
            {
                Logger.LogError(ex);
                harmony.UnpatchSelf();
            }
        }

        private static HarmonyMethod Hook(string name) { return new HarmonyMethod(typeof(Plugin), name); }
        private static void BeginList() { Rows.Clear(); }

        public static LUI_Text Track(LUI_Text name, Recipe recipe, bool unlocked)
        {
            // The game handles locked recipes, including their grey icons and amounts.
            if (unlocked) Rows.Add(new Row { Recipe = recipe, Name = name });
            return name;
        }

        private static void CheckInventory(UI_Crafting __instance)
        {
            if (__instance.active && Time.unscaledTime >= nextCheck) Refresh();
        }

        private static void Refresh()
        {
            nextCheck = Time.unscaledTime + .75f;
            if (CraftingHandler.instance == null || UI_Inventory.instance == null) return;
            foreach (var row in Rows)
            {
                if (row.Name.text == null) continue;
                bool ready = CraftingHandler.instance.HasItemsToCraftItem(row.Recipe);
                if (ready == row.Green) continue;
                row.Name.SetTextColor(ready ? Ready : Color.white);
                row.Green = ready;
            }
        }

        public static void LevelHeader(LUI_Text label)
        {
            string s = label.GetText().Trim();
            if (s == "Lv." || s == "Lv" || s == Loc.Get("LevelAbbreviated", "Lv.") || s == Loc.Get("LevelShort", "Lv")) label.SetText(Loc.Get("Level", "Level"));
            Fit(label, 14, 18);
        }

        private static void Fit(LUI_Text label, int min, int max)
        {
            label.text.resizeTextMinSize = min;
            label.text.resizeTextMaxSize = max;
            label.text.resizeTextForBestFit = true;
        }

        public static LUI_Text Product(LUI_Text label)
        {
            Fit(label, 17, 26);
            return label;
        }

        public static LUI_Text Amount(LUI_Text label)
        {
            label.SetText("\u00d7" + label.GetText());
            label.text.raycastTarget = false;
            Fit(label, 10, 15);
            return label;
        }

        public static void Ingredients(List<object> icons, LUIRect parent)
        {
            if (icons.Count == 0) return;
            float step = Mathf.Min(58f, 290f / icons.Count);
            parent.SetSize(step * icons.Count, 20f);
            for (int i = 0; i < icons.Count; ++i)
            {
                var icon = (LUI_Image)icons[i];
                // AddImage creates these on the canvas until the row layout adopts them.
                icon.SetParent(parent.GetParentTransform());
                float size = Mathf.Min(20f, step * .42f);
                icon.SetSize(size, size);
                icon.SetPosition(i * step, (size - 20f) / 2f);
                var amount = icon.spawnedObject.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (amount == null) continue;
                amount.rectTransform.anchoredPosition = new Vector2(size + 1f, (20f - size) / 2f);
                amount.rectTransform.sizeDelta = new Vector2(step - size - 3f, 20f);
            }
        }

        // Match vector constructors by both original coordinates. Refuse ambiguous layouts.
        private static int Pair(List<CodeInstruction> code, float x, float y, float w, float h, int count = 1)
        {
            int found = 0, index = -1;
            for (int i = 0; i + 2 < code.Count; ++i)
            {
                if (code[i].opcode != OpCodes.Ldc_R4 || !Equals(code[i].operand, x) ||
                    code[i+1].opcode != OpCodes.Ldc_R4 || !Equals(code[i+1].operand, y) ||
                    code[i+2].opcode != OpCodes.Newobj) continue;
                code[i].operand = w;
                code[i+1].operand = h;
                index = i;
                ++found;
            }
            if (found != count) throw new InvalidOperationException("Unexpected crafting vector " + x + ", " + y);
            return index;
        }

        private static int Find(List<CodeInstruction> code, string name, int occurrence = 1)
        {
            for (int i = 0; i < code.Count; ++i)
            {
                var method = code[i].operand as MethodInfo;
                if (method != null && method.Name == name && --occurrence == 0) return i;
            }
            throw new MissingMethodException(name);
        }

        private static CodeInstruction Call(string method)
        {
            return new CodeInstruction(OpCodes.Call, typeof(Plugin).GetMethod(method));
        }

        private static IEnumerable<CodeInstruction> Layout(IEnumerable<CodeInstruction> instructions)
        {
            var c = new List<CodeInstruction>(instructions);
            Pair(c, 0,-100, 0,-65);
            Pair(c, 650,510, 800,580, 2);
            Pair(c, 650,40, 800,40);
            Pair(c, 138,-40, 60,-40);
            Pair(c, 45,40, 280,40);
            Pair(c, 255,-40, 325,-40);
            Pair(c, 55,40, 90,40);
            Pair(c, 5,-70, 5,-80);
            Pair(c, 320,440, 410,500);
            Pair(c, 300,1000, 390,1000);
            Pair(c, -120,15, -127.5f,15);
            Pair(c, -170,15, -198,15);
            Pair(c, -70,15, -57,15);
            Pair(c, 100,40, 130,40, 3);
            Pair(c, 315,370, 375,440);
            Pair(c, 0,-75, 0,-108);
            int title = Pair(c, 0,-5, 0,-5);
            Pair(c, 315,128, 375,98);
            if (c[title-4].opcode != OpCodes.Ldc_I4_S || Convert.ToInt32(c[title-4].operand) != 30)
                throw new InvalidOperationException("Unexpected product title");
            c[title-4].operand = (sbyte)26;
            int level = Find(c, "AddText", 3);
            if (c[level+1].opcode != OpCodes.Pop) throw new InvalidOperationException("Unexpected level header");
            c[level+1] = Call("LevelHeader");
            c.Insert(Find(c, "AddText", 4)+1, Call("Product"));
            return c;
        }

        private static IEnumerable<CodeInstruction> ListLayout(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var c = new List<CodeInstruction>(instructions);
            Pair(c, 290,50, 380,50);
            int name = Pair(c, 50,-5, 50,-3);
            Pair(c, 200,20, 290,22);
            int ingredients = Pair(c, 150,-25, 50,-26);
            int amount = Pair(c, 5,-5, 5,-5, 2); // last pair belongs to the count
            Pair(c, 255,-5, 340,-5);
            if (c[name-3].opcode != OpCodes.Ldc_I4_4 || c[amount-3].opcode != OpCodes.Ldc_I4_4 ||
                c[ingredients-2].opcode != OpCodes.Ldc_I4_3)
                throw new InvalidOperationException("Unexpected recipe anchors");
            c[name-3].opcode = c[amount-3].opcode = OpCodes.Ldc_I4_3; // middle left
            c[ingredients-2].opcode = OpCodes.Ldc_I4_1; // top left pivot
            var min = c.Find(i => i.opcode == OpCodes.Ldc_I4 && Equals(i.operand, 460));
            if (min == null) throw new InvalidOperationException("Unexpected scroll height");
            min.operand = 500;
            c[Find(c, "FillRectsHorizontally")].operand = typeof(Plugin).GetMethod("Ingredients");
            c.Insert(Find(c, "AddText", 2)+1, Call("Amount"));

            // Reuse the game's recipe and level-check locals from the button setup.
            int button = Find(c, "AddButton");
            var locals = original.GetMethodBody().LocalVariables;
            if (locals[9].LocalType != typeof(Recipe) || locals[11].LocalType != typeof(bool) ||
                c[button-5].opcode != OpCodes.Ldloc_S || c[button+2].opcode != OpCodes.Ldloc_S ||
                ((LocalVariableInfo)c[button-5].operand).LocalIndex != 9 ||
                ((LocalVariableInfo)c[button+2].operand).LocalIndex != 11)
                throw new InvalidOperationException("Unexpected recipe variables");
            c.InsertRange(Find(c, "AddText")+1, new[] {
                new CodeInstruction(OpCodes.Ldloc_S, c[button-5].operand),
                new CodeInstruction(OpCodes.Ldloc_S, c[button+2].operand), Call("Track") });
            return c;
        }
    }
}
