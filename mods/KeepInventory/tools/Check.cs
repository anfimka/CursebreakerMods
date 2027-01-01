using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using KeepInventory;
using Assets.Scripts.UI;
using Vector3 = UnityEngine.Vector3;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using Mono.Cecil;

class Check
{
    static void Main(string[] dirs)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
            foreach (string dir in dirs) {
                string path = Path.Combine(dir, new AssemblyName(e.Name).Name + ".dll");
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        CheckText.Initialize();
        Run();
        CheckMessages();
        CheckMarkers();
    }

    static void CheckMarkers()
    {
        foreach (var name in new[] { "CreateDeathLocationIcon", "Update" })
            if (typeof(RespawnPointHandler).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null) == null) throw new Exception("Missing " + name);

        var marker = new Vector3(20, 11.5f, 30);
        if (!DeathMarker.Reached(new Vector3(23, 10, 34), marker) ||
            !DeathMarker.Reached(new Vector3(20, 10, 30), marker) ||
            DeathMarker.Reached(new Vector3(25.01f, 10, 30), marker) ||
            DeathMarker.Reached(new Vector3(20, 16, 30), marker))
            throw new Exception("Death marker radius");

        var hud = (UI_HUDIcons)FormatterServices.GetUninitializedObject(typeof(UI_HUDIcons));
        var other = new UI_HUDIcons.Icon { name = "Other" };
        var icons = new List<UI_HUDIcons.Icon> {
            new UI_HUDIcons.Icon { name = "DeathLocation" }, other,
            new UI_HUDIcons.Icon { name = "DeathLocation" }
        };
        typeof(UI_HUDIcons).GetField("icons", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hud, icons);
        UI_HUDIcons.instance = hud;
        var state = (RespawnPointHandler)FormatterServices.GetUninitializedObject(typeof(RespawnPointHandler));
        RespawnPointHandler.instance = state;
        state.showDeathLocationTimer = 123;
        state.showDeathLocationPosition = marker;
        DeathMarker.BeforeCreate();
        if (icons.Count != 1 || icons[0] != other || state.showDeathLocationTimer != 123 ||
            !state.showDeathLocationPosition.Equals(marker)) throw new Exception("Replacing death markers");
        icons.Add(new UI_HUDIcons.Icon { name = "DeathLocation" });
        DeathMarker.CheckArrival(state, new Vector3(26, 10, 30));
        if (icons.Count != 2 || state.showDeathLocationTimer != 123) throw new Exception("Too far away");
        DeathMarker.CheckArrival(state, new Vector3(25, 10, 30));
        if (icons.Count != 1 || icons[0] != other || state.showDeathLocationTimer != 0)
            throw new Exception("Marker still active on arrival");
    }

    static void CheckMessages()
    {
        using (var game = AssemblyDefinition.ReadAssembly(typeof(Player).Assembly.Location))
        {
            foreach (var target in DeathMessages.TargetMethods())
            {
                var method = (MethodDefinition)game.MainModule.LookupToken(target.MetadataToken);
                var input = new List<CodeInstruction>();
                foreach (var op in method.Body.Instructions)
                {
                    if (op.OpCode.Code == Mono.Cecil.Cil.Code.Ldstr)
                        input.Add(new CodeInstruction(OpCodes.Ldstr, op.Operand));
                    else if (op.OpCode.Code == Mono.Cecil.Cil.Code.Ldc_R4)
                        input.Add(new CodeInstruction(OpCodes.Ldc_R4, op.Operand));
                    else if (op.OpCode.Code == Mono.Cecil.Cil.Code.Callvirt)
                        input.Add(new CodeInstruction(OpCodes.Callvirt, op.Operand));
                }
                var output = DeathMessages.Transpiler(input).ToList();
                var strings = output.Where(op => op.opcode == OpCodes.Ldstr).Select(op => (string)op.operand).ToList();
                if (strings.Any(s => s.Contains("60 minutes") || s.Contains("DeathLocation") || s.Contains("Scavenger")))
                    throw new Exception("Stale death information in " + target);
                if (target.DeclaringType == typeof(UI_DeathInfo))
                {
                    int icon = output.FindIndex(op => Equals(op.operand, "BottomRightTabs/Equipment"));
                    if (icon < 0 || output.Skip(icon).TakeWhile(op => op.opcode != OpCodes.Callvirt)
                        .Count(op => Equals(op.operand, 50f)) != 2 ||
                        !strings.Contains("BottomRightTabs/Inventory") ||
                        !strings.Any(s => s.StartsWith(CheckText.Pick("You’ve come back", "Вы вернулись"))) ||
                        !strings.Any(s => s.StartsWith(CheckText.Pick("Your gear", "Экипировка"))))
                        throw new Exception("Death window text or icons");
                }
                else if (!strings.Any(s => s.StartsWith(CheckText.Pick("When you die, your items", "После смерти вещи"))))
                    throw new Exception("Death tutorial text");
            }
        }
    }

    static void Run()
    {
        var target = typeof(Player).GetMethod("DropItemsOnDeath",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null, Type.EmptyTypes, null);
        if (target == null || target.ReturnType != typeof(void)) throw new Exception("Missing game method");
        if (KeepInventoryPatch.Prefix()) throw new Exception("Normal death should skip loot loss");

        // Simulate a live Unity object for the null comparison without starting the engine.
        var handler = (Q71BossPlantHandler)FormatterServices.GetUninitializedObject(typeof(Q71BossPlantHandler));
        typeof(UnityEngine.Object).GetField("m_CachedPtr", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(handler, new IntPtr(1));
        Q71BossPlantHandler.instance = handler;
        if (KeepInventoryPatch.Prefix()) throw new Exception("Inactive quest should skip loot loss");
        handler.active = true;
        if (!KeepInventoryPatch.Prefix()) throw new Exception("Quest branch must run");
    }
}

