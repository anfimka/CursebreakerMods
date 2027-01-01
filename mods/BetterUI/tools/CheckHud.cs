using System;
using System.Reflection;
using BetterHUD;
using HarmonyLib;
using System.Reflection.Emit;

static class CheckHud
{
    public static void Run()
    {
        var add = AccessTools.Method(typeof(UI_UnitSelectedAbility), "Add", new[] { typeof(Unit) });
        var code = PatchProcessor.GetOriginalInstructions(add);
        int parts = 0;
        for (int i = 1; i < code.Count; i++)
        {
            var call = code[i].operand as MethodInfo;
            if (call == null || call.DeclaringType != typeof(LUI.LUI_Core) || call.Name != "AddImage" ||
                code[i-1].opcode != OpCodes.Ldloc_0) continue;
            if (i < 6 || !code[i-6].Calls(typeof(UnityEngine.Vector2).GetProperty("zero").GetGetMethod()))
                throw new Exception("Selected ability part origin changed");
            parts++;
        }
        if (parts != 2 || !code.Exists(i => i.Calls(AccessTools.Method(typeof(LUI.LUI_Image), "AddMask"))))
            throw new Exception("Selected ability mask or frame changed");
        Console.WriteLine("BetterHUD: selected ability mask and frame origins verified");
        var timer = typeof(UI_HUD).GetField("container_actionTimer",
            BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
        if (timer == null || timer.FieldType != typeof(LUI.LUIRect))
            throw new Exception("ActionTimer container changed");
        for (int rows = 1; rows <= 4; rows++)
        foreach (int buffs in new[] { 50, 85, 125 })
        foreach (int cast in new[] { 30, 50, 75, 125 })
        foreach (int gap in new[] { 0, 6, 22, 100 })
        {
            var layout = new Layout(rows, buffs, cast, gap, 6);
            float radius = buffs * 0.25f;
            float glow = layout.CastOffset + 105 * layout.CastScale;
            if (Math.Abs(layout.BuffY - radius - (50 * rows + 7 + gap)) > 0.001f ||
                Math.Abs(glow - layout.BuffY - radius - 6) > 0.001f ||
                layout.BuffX(0, 1) != 0 || layout.BuffX(0, 4) != -layout.BuffX(3, 4) ||
                layout.BuffX(1, 2) - layout.BuffX(0, 2) <= 2 * radius)
                throw new Exception("HUD spacing or alignment failed");
        }
        Console.WriteLine("BetterHUD: timer field and 192 layout combinations verified");
    }
}
