using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Collections.Generic;
using HarmonyLib;

class Check
{
    static int Main(string[] dirs)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
            foreach (string dir in dirs) {
                string path = Path.Combine(dir, new AssemblyName(e.Name).Name + ".dll");
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        CheckText.Initialize();
        try {
            if (dirs.Length == 4 && dirs[3] == "traits") {
                CheckTraits.Values(dirs[0]);
                return 0;
            }
            Test("Setup", "Layout", "LevelHeader", "Product");
            Test("RefreshCraftingList", "ListLayout", "Track", "Amount", "Ingredients");
            CheckIngredientParent();
            CheckInventory.Run();
            CheckAbilities.Run();
            CheckTraits.Run();
            CheckItems.Run(dirs[0]);
            CheckHud.Run();
            return 0;
        } catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }

    static void CheckIngredientParent()
    {
        var method = typeof(BetterCraftingUI.Plugin).GetMethod("Ingredients");
        var gen = new DynamicMethod("VerifyParent", typeof(void), Type.EmptyTypes).GetILGenerator();
        var code = PatchProcessor.GetOriginalInstructions(method, gen);
        int attach = code.FindIndex(i => i.Calls(typeof(LUI.LUI_Element).GetMethod("SetParent")));
        int position = code.FindIndex(i => i.Calls(typeof(LUI.LUIRect).GetMethod("SetPosition", new[] {typeof(float), typeof(float)})));
        if (attach < 2 || code[attach-2].opcode != OpCodes.Ldarg_1 ||
            !code[attach-1].Calls(typeof(LUI.LUIRect).GetMethod("GetParentTransform")) || position <= attach)
            throw new Exception("Ingredient icon must be attached to its row before positioning");
        Console.WriteLine("Ingredient row attachment verified");
    }

    static void Test(string name, string patch, params string[] calls)
    {
        var method = typeof(UI_Crafting).GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        var gen = new DynamicMethod("Verify", typeof(void), Type.EmptyTypes).GetILGenerator();
        var code = PatchProcessor.GetOriginalInstructions(method, gen);
        var transform = typeof(BetterCraftingUI.Plugin).GetMethod(patch, BindingFlags.NonPublic | BindingFlags.Static);
        var args = patch == "Layout" ? new object[]{code} : new object[]{code,method};
        var output = ((IEnumerable<CodeInstruction>)transform.Invoke(null,args)).ToList();
        foreach (string call in calls)
            if (output.Count(i => i.opcode == OpCodes.Call && Equals(i.operand, typeof(BetterCraftingUI.Plugin).GetMethod(call))) != 1)
                throw new Exception("Missing or repeated call " + call);
        if (patch == "Layout") {
            Vector(output, 800,580,2);
            Vector(output, 410,500,1);
            Vector(output, 375,440,1);
            Vector(output, 130,40,3);
            Vector(output, 280,40,1);
            Vector(output, 90,40,1);
            Vector(output, 375,98,1);
        } else {
            Vector(output, 380,50,1);
            Vector(output, 290,22,1);
            Vector(output, 50,-26,1);
            Vector(output, 340,-5,1);
        }
        Console.WriteLine("{0}: {1} -> {2} instructions", name, code.Count, output.Count);
    }

    static void Vector(List<CodeInstruction> code, float x, float y, int count)
    {
        for (int i = 0; i + 2 < code.Count; i++)
            if (Equals(code[i].operand, x) && Equals(code[i+1].operand, y) && code[i+2].opcode == OpCodes.Newobj)
                count--;
        if (count != 0) throw new Exception("Unexpected vector count for " + x + ", " + y);
    }
}
