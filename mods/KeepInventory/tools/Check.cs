using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using KeepInventory;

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
        Run();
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

