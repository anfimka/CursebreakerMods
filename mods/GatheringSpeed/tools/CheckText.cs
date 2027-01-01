using System;
using System.IO;
using System.Reflection;

internal static class CheckText
{
    private static bool russian;
    internal static string Pick(string en, string ru) { return russian ? ru : en; }

    internal static void Initialize()
    {
        string path = Environment.GetEnvironmentVariable("CURSEBREAKER_TEST_LOCALE");
        russian = !string.IsNullOrEmpty(path);
        if (!russian) return;
        var provider = Assembly.LoadFrom(Path.Combine(path, "ModLocalization.dll"));
        Action<string> fail = message => { throw new Exception(message); };
        provider.GetType("ModLocalization.Catalog").GetMethod("Install").Invoke(null,
            new object[] { Path.Combine(path, "Mods"), fail });
    }
}
