using System;
using System.Collections.Generic;
using System.Globalization;

// The optional provider publishes immutable tables before this plugin's Awake.
internal static class Loc
{
    private const string Prefix = "Cursebreaker.ModLocalization.v1.";
    private static readonly AppDomain Domain = AppDomain.CurrentDomain;
    private static readonly Dictionary<string, string> Shared = Table("Common");
    private static readonly Dictionary<string, string> Local = Table("GatheringSpeed");
    internal static readonly CultureInfo Culture =
        Domain.GetData(Prefix + "Culture") as CultureInfo ?? CultureInfo.InvariantCulture;

    static Loc() { }

    private static Dictionary<string, string> Table(string name)
    {
        var load = Domain.GetData(Prefix + "Load") as Func<string, Dictionary<string, string>>;
        return load == null ? null : load(name);
    }

    internal static string Get(string key, string english)
    {
        string value;
        if (Local != null && Local.TryGetValue(key, out value)) return value;
        if (Shared != null && Shared.TryGetValue(key, out value)) return value;
        return english;
    }

    internal static string Format(string key, string english, params object[] args)
    {
        try { return string.Format(Culture, Get(key, english), args); }
        catch (FormatException) { return string.Format(Culture, english, args); }
    }
}
