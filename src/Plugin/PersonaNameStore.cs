using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace L1nkO.PersonaRenamer
{
    public sealed class PersonaSlot
    {
        public string TechName { get; }
        public string NameKey { get; }
        public string DefaultZhName { get; }
        public string IconRelativePath { get; }

        public PersonaSlot(string techName, string nameKey, string defaultZhName, string iconRelativePath)
        {
            TechName = techName;
            NameKey = nameKey;
            DefaultZhName = defaultZhName;
            IconRelativePath = iconRelativePath;
        }
    }

    public sealed class PersonaNameConfig
    {
        public string Empathy { get; set; } = "";
        public string Tech { get; set; } = "";
        public string Troll { get; set; } = "";
        public string Kitsch { get; set; } = "";
    }

    public static class PersonaNameStore
    {
        public static readonly PersonaSlot[] Slots =
        {
            new PersonaSlot("Empathy", "Empathy_name", "共情", @"Sprites\Resources\Art\UI\Icon\Decoration\Skin\A_Empathy.png"),
            new PersonaSlot("Tech",    "Tech_name",    "技术", @"Sprites\Resources\Art\UI\Icon\Decoration\Skin\A_Tech.png"),
            new PersonaSlot("Troll",   "Troll_name",   "键政", @"Sprites\Resources\Art\UI\Icon\Decoration\Skin\A_Troll.png"),
            new PersonaSlot("Kitsch",  "Kitsch_name",  "媚俗", @"Sprites\Resources\Art\UI\Icon\Decoration\Skin\A_Kitsch.png"),
        };

        private static readonly object Sync = new object();
        private static string _configPath;
        private static PersonaNameConfig _config = new PersonaNameConfig();
        private static readonly Dictionary<string, string> _byTech = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> _byKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static KeyValuePair<string, string>[] _textReplacements = Array.Empty<KeyValuePair<string, string>>();

        public static event Action Changed;

        public static string ConfigPath => _configPath;

        public static void Initialize(string dataDirectory)
        {
            lock (Sync)
            {
                if (!string.IsNullOrEmpty(dataDirectory))
                {
                    Directory.CreateDirectory(dataDirectory);
                    _configPath = Path.Combine(dataDirectory, "persona_names.json");
                }
                LoadInternal();
            }
        }

        public static void Reload()
        {
            lock (Sync)
            {
                LoadInternal();
            }
            Changed?.Invoke();
        }

        public static string GetCustomName(string techName)
        {
            if (string.IsNullOrEmpty(techName)) return string.Empty;
            lock (Sync)
            {
                return _byTech.TryGetValue(techName, out var val) ? val : string.Empty;
            }
        }

        public static bool TryGetByTechName(string techName, out string customName)
        {
            customName = null;
            if (string.IsNullOrEmpty(techName)) return false;
            lock (Sync)
            {
                if (_byTech.TryGetValue(techName, out var val) && !string.IsNullOrEmpty(val))
                {
                    customName = val;
                    return true;
                }
            }
            return false;
        }

        public static bool TryGetByLocalizationKey(string term, out string customName)
        {
            customName = null;
            if (string.IsNullOrEmpty(term)) return false;
            lock (Sync)
            {
                if (_byKey.TryGetValue(term, out var val) && !string.IsNullOrEmpty(val))
                {
                    customName = val;
                    return true;
                }
            }
            return false;
        }

        public static void SetCustomName(string techName, string value)
        {
            var cleaned = (value ?? string.Empty).Trim();
            if (cleaned.Length > 16) cleaned = cleaned.Substring(0, 16);

            bool modified = false;
            lock (Sync)
            {
                switch (techName)
                {
                    case "Empathy":
                        if (_config.Empathy != cleaned) { _config.Empathy = cleaned; modified = true; }
                        break;
                    case "Tech":
                        if (_config.Tech != cleaned) { _config.Tech = cleaned; modified = true; }
                        break;
                    case "Troll":
                        if (_config.Troll != cleaned) { _config.Troll = cleaned; modified = true; }
                        break;
                    case "Kitsch":
                        if (_config.Kitsch != cleaned) { _config.Kitsch = cleaned; modified = true; }
                        break;
                }

                if (modified)
                {
                    RebuildCacheLocked();
                    SaveInternalLocked();
                }
            }

            if (modified)
            {
                Changed?.Invoke();
            }
        }

        public static void ResetAll()
        {
            lock (Sync)
            {
                _config = new PersonaNameConfig();
                RebuildCacheLocked();
                SaveInternalLocked();
            }
            Changed?.Invoke();
        }

        public static bool HasAnyReplacement()
        {
            return _textReplacements.Length > 0;
        }

        public static string ReplacePlainText(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            var pairs = _textReplacements;
            if (pairs.Length == 0) return input;

            string result = input;
            for (int i = 0; i < pairs.Length; i++)
            {
                var p = pairs[i];
                if (result.IndexOf(p.Key, StringComparison.Ordinal) >= 0)
                {
                    result = result.Replace(p.Key, p.Value);
                }
            }
            return result;
        }

        /// <summary>
        /// Replaces only visible text outside &lt;...&gt;, {...}, and [...] markup tags so TextAnimator / FairyGUI tags stay intact.
        /// </summary>
        public static string ReplaceMarkupText(string input)
        {
            if (string.IsNullOrEmpty(input)) return input;
            var pairs = _textReplacements;
            if (pairs.Length == 0) return input;

            bool anyHit = false;
            for (int i = 0; i < pairs.Length; i++)
            {
                if (input.IndexOf(pairs[i].Key, StringComparison.Ordinal) >= 0)
                {
                    anyHit = true;
                    break;
                }
            }
            if (!anyHit) return input;

            var sb = new StringBuilder(input.Length + 16);
            int idx = 0;
            int len = input.Length;
            while (idx < len)
            {
                char ch = input[idx];
                if (ch == '<' || ch == '{' || ch == '[')
                {
                    char close = ch == '<' ? '>' : (ch == '{' ? '}' : ']');
                    int end = input.IndexOf(close, idx + 1);
                    if (end > idx)
                    {
                        sb.Append(input, idx, end - idx + 1);
                        idx = end + 1;
                        continue;
                    }
                }

                int nextTag = FindNextTagStart(input, idx);
                string segment = nextTag < 0 ? input.Substring(idx) : input.Substring(idx, nextTag - idx);
                sb.Append(ReplacePlainText(segment));
                idx = nextTag < 0 ? len : nextTag;
            }
            return sb.ToString();
        }

        private static int FindNextTagStart(string text, int startIndex)
        {
            for (int i = startIndex; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<' || c == '{' || c == '[')
                {
                    return i;
                }
            }
            return -1;
        }

        private static void LoadInternal()
        {
            try
            {
                if (!string.IsNullOrEmpty(_configPath) && File.Exists(_configPath))
                {
                    var json = File.ReadAllText(_configPath, Encoding.UTF8);
                    _config = JsonConvert.DeserializeObject<PersonaNameConfig>(json) ?? new PersonaNameConfig();
                }
                else
                {
                    _config = new PersonaNameConfig();
                    SaveInternalLocked();
                }
            }
            catch
            {
                _config = new PersonaNameConfig();
            }

            RebuildCacheLocked();
        }

        private static void SaveInternalLocked()
        {
            if (string.IsNullOrEmpty(_configPath)) return;
            try
            {
                var json = JsonConvert.SerializeObject(_config, Formatting.Indented);
                File.WriteAllText(_configPath, json, new UTF8Encoding(false));
            }
            catch
            {
                // Ignore disk write failure to avoid crashing settings UI.
            }
        }

        private static void RebuildCacheLocked()
        {
            _byTech.Clear();
            _byKey.Clear();

            var pairs = new List<KeyValuePair<string, string>>(4);
            RegisterSlotLocked(Slots[0], _config.Empathy, pairs);
            RegisterSlotLocked(Slots[1], _config.Tech, pairs);
            RegisterSlotLocked(Slots[2], _config.Troll, pairs);
            RegisterSlotLocked(Slots[3], _config.Kitsch, pairs);

            // Longer source terms first so partial matches never shadow longer terms.
            pairs.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            _textReplacements = pairs.ToArray();
        }

        private static void RegisterSlotLocked(PersonaSlot slot, string rawValue, List<KeyValuePair<string, string>> pairs)
        {
            var val = (rawValue ?? string.Empty).Trim();
            _byTech[slot.TechName] = val;
            _byKey[slot.NameKey] = val;
            if (!string.IsNullOrEmpty(val) && !string.Equals(val, slot.DefaultZhName, StringComparison.Ordinal))
            {
                pairs.Add(new KeyValuePair<string, string>(slot.DefaultZhName, val));
            }
        }
    }
}
