using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;
using System.Runtime.Serialization.Json;

namespace ModLocalization
{
    [BepInPlugin("cursebreaker.modlocalization", "ModLocalization", "1.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            Catalog.Install(Path.Combine(Path.GetDirectoryName(Info.Location), "Mods"),
                message => Logger.LogWarning(message));
        }
    }

    public static class Catalog
    {
        private const string Prefix = "Cursebreaker.ModLocalization.v1.";

        public static void Install(string folder, Action<string> warn)
        {
            var domain = AppDomain.CurrentDomain;
            var tables = new Dictionary<string, Dictionary<string, string>>();
            Func<string, Dictionary<string, string>> load = delegate(string name)
            {
                lock (tables)
                {
                    Dictionary<string, string> table;
                    if (tables.TryGetValue(name, out table)) return table;
                    if (!System.Text.RegularExpressions.Regex.IsMatch(name, @"\A[A-Za-z][A-Za-z0-9]*\z")) return null;
                    try
                    {
                        var reader = new DataContractJsonSerializer(typeof(Dictionary<string, string>),
                            new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
                        using (var stream = File.OpenRead(Path.Combine(folder, name + ".json")))
                            table = (Dictionary<string, string>)reader.ReadObject(stream);
                        if (table == null) throw new InvalidDataException("Empty catalog");
                        foreach (var key in new List<string>(table.Keys))
                            if (string.IsNullOrWhiteSpace(table[key])) table.Remove(key);
                    }
                    catch (Exception ex)
                    {
                        warn(name + ": " + ex.Message);
                        table = null;
                    }
                    tables[name] = table;
                    return table;
                }
            };
            // Legacy Russian packs have no culture file. A custom pack replaces Mods as a unit.
            CultureInfo culture = CultureInfo.GetCultureInfo("ru-RU");
            string path = Path.Combine(folder, "Culture.txt");
            if (File.Exists(path))
            {
                try { culture = CultureInfo.GetCultureInfo(File.ReadAllText(path).Trim()); }
                catch (Exception ex)
                {
                    warn("Culture.txt: " + ex.Message);
                    culture = CultureInfo.InvariantCulture;
                }
            }
            domain.SetData(Prefix + "Culture", culture);
            domain.SetData(Prefix + "Load", load);
        }
    }
}
