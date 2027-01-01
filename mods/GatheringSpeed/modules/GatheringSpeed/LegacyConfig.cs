using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;

namespace GatheringSpeed
{
    // These are serialized names from version 1.2.0, never UI strings.
    internal static class LegacyConfig
    {
        internal static Dictionary<string, string> Read(string path)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            if (!File.Exists(path)) return values;
            string section = "";
            foreach (string line in File.ReadLines(path))
            {
                string text = line.Trim();
                if (text.StartsWith("#")) continue;
                if (text.StartsWith("[") && text.EndsWith("]"))
                    section = text.Substring(1, text.Length - 2).Trim();
                int split = text.IndexOf('=');
                if (split > 0) values[section + "/" + text.Substring(0, split).Trim()] = text.Substring(split + 1).Trim();
            }
            return values;
        }

        internal static void Import(Dictionary<string, string> values, params ConfigEntryBase[] settings)
        {
            const string rate = "Сокращение времени за уровень/";
            string[] old = { rate + "Рубка деревьев", rate + "Горное дело", rate + "Рыбалка", rate + "Алхимия",
                "Общие настройки/Максимальное сокращение времени", "Шахтные тоннели/Ускорять удары по породе" };
            for (int i = 0; i < old.Length; i++)
            {
                var definition = settings[i].Definition;
                string value;
                if (!values.ContainsKey(definition.Section + "/" + definition.Key) && values.TryGetValue(old[i], out value))
                    settings[i].SetSerializedValue(value);
            }
        }
    }
}
