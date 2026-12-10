using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;

namespace StackIT
{
    // 0.4.0 "9L" (libs-Tools/IMPLEMENTATIONS/9L-LOCALIZATION.md, after Njord 2.1.2's Core/NjordLocalization.cs): every string a
    // player sees is a "stackit_" token in the player's game language.
    //
    // StackIT has no Jotunn, so it does what Jotunn does by hand: a Localization.SetupLanguage postfix writes StackIT's words
    // into Valheim's own dictionary, English first and the language on top, so a key a language lacks stays English.
    //
    // Where a word comes from (later wins, key by key):
    //   1. English, compiled in below: always there, so a token can never show as "[stackit_...]".
    //   2. Translations/<Language>/stackit.json, embedded in the DLL (the English file is the source for translators).
    //   3. BepInEx/config/StackIT/Translations/<Language>/*.json on the player's machine: fix a word or add a language with no
    //      rebuild. A broken file is a warning and is skipped; unknown keys are ignored.
    // Config names and descriptions, and the log, stay English (9L trap 6): they are file keys and console text.
    // Nothing here travels to another player: the harvest hint and the cap message are shown only on the machine that made them.
    public static class StackITText
    {
        // The English source. Translations/English/stackit.json must say exactly the same (tools/check_translations.py).
        public static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            { "stackit_harvest_all", "Harvest all" },
            { "stackit_harvested_of", "Harvested $1 of $2 nearby" },
            { "stackit_key_shift", "Shift" },
            { "stackit_key_ctrl", "Ctrl" },
            { "stackit_key_alt", "Alt" },
        };
    }

    public static class StackITLocalization
    {
        public const string ResourcePrefix = "StackIT.Translations.";
        public const string TemplateFile = "TEMPLATE-English.json";
        public static string OverrideDir => Path.Combine(Paths.ConfigPath, "StackIT", "Translations");

        /// <summary>Every language StackIT knows and its words: English, the built-in nine, and the player's overrides.</summary>
        public static readonly Dictionary<string, Dictionary<string, string>> Languages =
            new Dictionary<string, Dictionary<string, string>>();

        /// <summary>Languages and token counts loaded, for the log and the test driver.</summary>
        public static readonly Dictionary<string, int> Loaded = new Dictionary<string, int>();

        private static readonly AccessTools.FieldRef<Localization, Dictionary<string, string>> Translations =
            AccessTools.FieldRefAccess<Localization, Dictionary<string, string>>("m_translations");

        private static bool _setUp;

        /// <summary>From Plugin.Awake: reads the built-in and the override files once. Harmless on a headless server.</summary>
        public static void Setup()
        {
            if (_setUp)
            {
                return;
            }

            _setUp = true;

            Languages.Clear();
            Languages["English"] = new Dictionary<string, string>(StackITText.English);

            try { LoadEmbedded(); }
            catch (Exception e) { Plugin.Log.LogWarning($"Built-in translations not loaded (English stays): {e.Message}"); }

            try { LoadOverrides(); }
            catch (Exception e) { Plugin.Log.LogWarning($"Translation overrides not loaded: {e.Message}"); }

            Loaded.Clear();
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, Dictionary<string, string>> language in Languages)
            {
                Loaded[language.Key] = language.Value.Count;
                parts.Add($"{language.Key} {language.Value.Count}");
            }

            Plugin.Log.LogInfo($"Localization: {Loaded.Count} languages ({string.Join(", ", parts)}) of {StackITText.English.Count} tokens.");

            WriteTemplate();
        }

        /// <summary>
        /// From Plugin.Awake: a Localization that is already up gets the words now. It is read through the private field, never
        /// through Localization.instance, whose getter BUILDS a Localization when there is none (on a headless server too).
        /// </summary>
        public static void ApplyToExisting()
        {
            try
            {
                Localization existing = AccessTools.Field(typeof(Localization), "m_instance")?.GetValue(null) as Localization;
                if (existing != null)
                {
                    Apply(existing, existing.GetSelectedLanguage());
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not add StackIT's words to the running game (they arrive with the next language change): {e.Message}");
            }
        }

        /// <summary>The words for <paramref name="language"/>: English under the language.</summary>
        public static Dictionary<string, string> WordsFor(string language)
        {
            Dictionary<string, string> words = new Dictionary<string, string>(StackITText.English);

            string key = !string.IsNullOrEmpty(language) && Languages.ContainsKey(language) ? language : "English";
            foreach (KeyValuePair<string, string> word in Languages[key])
            {
                words[word.Key] = word.Value;
            }

            return words;
        }

        /// <summary>From the Localization.SetupLanguage postfix: puts StackIT's words for <paramref name="language"/> into
        /// Valheim's dictionary and empties its cache.</summary>
        public static void Apply(Localization loc, string language)
        {
            if (loc == null)
            {
                return;
            }

            if (!_setUp)
            {
                Setup();
            }

            try
            {
                Dictionary<string, string> map = Translations(loc);
                foreach (KeyValuePair<string, string> word in WordsFor(language))
                {
                    map[word.Key] = word.Value;
                }

                // Localize keeps an LRU cache of what it has already translated: without a flush a word looked up before
                // the language changed would keep showing in the old one.
                object cache = AccessTools.Field(typeof(Localization), "m_cache")?.GetValue(loc);
                cache?.GetType().GetMethod("EvictAll")?.Invoke(cache, null);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not add StackIT's words: {e.Message}");
            }
        }

        private static void LoadEmbedded()
        {
            Assembly asm = typeof(StackITLocalization).Assembly;
            foreach (string name in asm.GetManifestResourceNames())
            {
                if (!name.StartsWith(ResourcePrefix, StringComparison.Ordinal) || !name.EndsWith(".json", StringComparison.Ordinal))
                {
                    continue;
                }

                string lang = name.Substring(ResourcePrefix.Length, name.Length - ResourcePrefix.Length - ".json".Length);
                try
                {
                    using (Stream stream = asm.GetManifestResourceStream(name))
                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        Merge(lang, reader.ReadToEnd(), "built-in " + lang);
                    }
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning($"Built-in {lang} translation skipped: {e.Message}");
                }
            }
        }

        private static void LoadOverrides()
        {
            string root = OverrideDir;
            if (!Directory.Exists(root))
            {
                return;
            }

            foreach (string dir in Directory.GetDirectories(root))
            {
                string lang = Path.GetFileName(dir);
                foreach (string file in Directory.GetFiles(dir, "*.json"))
                {
                    try
                    {
                        Merge(lang, File.ReadAllText(file, Encoding.UTF8), $"{lang}/{Path.GetFileName(file)}");
                        Plugin.Log.LogInfo($"translation override loaded: {lang}/{Path.GetFileName(file)}");
                    }
                    catch (Exception e)
                    {
                        Plugin.Log.LogWarning($"{lang}/{Path.GetFileName(file)} skipped: {e.Message}");
                    }
                }
            }
        }

        private static void Merge(string lang, string json, string source)
        {
            if (string.IsNullOrEmpty(lang) || !char.IsUpper(lang[0]))
            {
                Plugin.Log.LogWarning($"{source}: '{lang}' is not a Valheim language name (e.g. German, Portuguese_Brazilian); skipped.");
                return;
            }

            Dictionary<string, string> parsed = FlatJson.Parse(json);
            if (!Languages.TryGetValue(lang, out Dictionary<string, string> words))
            {
                Languages[lang] = words = new Dictionary<string, string>();
            }

            int unknown = 0;
            foreach (KeyValuePair<string, string> pair in parsed)
            {
                string key = pair.Key.TrimStart('$');
                if (string.IsNullOrEmpty(pair.Value))
                {
                    continue;   // empty = "not translated yet": English shows
                }

                if (!StackITText.English.ContainsKey(key))
                {
                    unknown++;
                    continue;
                }

                words[key] = pair.Value;
            }

            if (unknown > 0)
            {
                Plugin.Log.LogWarning($"{source}: {unknown} unknown key(s) ignored.");
            }
        }

        // The current English source next to the overrides, for anyone writing a translation. It sits at the folder's top
        // level, where nothing is loaded from, and is rewritten only when the English changed.
        private static void WriteTemplate()
        {
            try
            {
                string text = FlatJson.Write(StackITText.English);
                string path = Path.Combine(OverrideDir, TemplateFile);
                if (File.Exists(path) && File.ReadAllText(path, Encoding.UTF8) == text)
                {
                    return;
                }

                Directory.CreateDirectory(OverrideDir);
                File.WriteAllText(path, text, new UTF8Encoding(false));
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Translation template not written (non-fatal): {e.Message}");
            }
        }
    }

    /// <summary>
    /// A JSON object of string values, nothing more: what a translation file is. Copied from Njord's FlatJson. Anything else
    /// (a nested object, a number, a trailing comma) is an error, and the file is skipped with a warning.
    /// </summary>
    public static class FlatJson
    {
        public static Dictionary<string, string> Parse(string json)
        {
            Dictionary<string, string> result = new Dictionary<string, string>();
            int i = 0;
            if (json == null)
            {
                throw new FormatException("empty file");
            }

            if (json.Length > 0 && json[0] == '﻿')
            {
                i++;   // a BOM is tolerated here; check_translations refuses it in the repo
            }

            Skip(json, ref i);
            Expect(json, ref i, '{');
            Skip(json, ref i);
            if (Peek(json, i) == '}')
            {
                i++;
                return End(json, i, result);
            }

            while (true)
            {
                Skip(json, ref i);
                string key = ReadString(json, ref i);
                Skip(json, ref i);
                Expect(json, ref i, ':');
                Skip(json, ref i);
                string value = ReadString(json, ref i);
                result[key] = value;
                Skip(json, ref i);
                char c = Peek(json, i);
                if (c == ',')
                {
                    i++;
                    continue;
                }

                if (c == '}')
                {
                    i++;
                    return End(json, i, result);
                }

                throw new FormatException($"',' or '}}' expected at character {i}");
            }
        }

        private static Dictionary<string, string> End(string json, int i, Dictionary<string, string> result)
        {
            Skip(json, ref i);
            if (i < json.Length)
            {
                throw new FormatException($"text after the closing '}}' at character {i}");
            }

            return result;
        }

        private static char Peek(string s, int i) => i < s.Length ? s[i] : '\0';

        private static void Skip(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i]))
            {
                i++;
            }
        }

        private static void Expect(string s, ref int i, char c)
        {
            if (Peek(s, i) != c)
            {
                throw new FormatException($"'{c}' expected at character {i}");
            }

            i++;
        }

        private static string ReadString(string s, ref int i)
        {
            Expect(s, ref i, '"');
            StringBuilder sb = new StringBuilder();
            while (true)
            {
                if (i >= s.Length)
                {
                    throw new FormatException("a string never ends");
                }

                char c = s[i++];
                if (c == '"')
                {
                    return sb.ToString();
                }

                if (c != '\\')
                {
                    sb.Append(c);
                    continue;
                }

                if (i >= s.Length)
                {
                    throw new FormatException("a string never ends");
                }

                char e = s[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 > s.Length)
                        {
                            throw new FormatException("a \\u escape is cut short");
                        }

                        sb.Append((char)int.Parse(s.Substring(i, 4), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default:
                        throw new FormatException($"unknown escape \\{e} at character {i - 1}");
                }
            }
        }

        public static string Write(Dictionary<string, string> words)
        {
            StringBuilder sb = new StringBuilder("{\n");
            int n = 0;
            foreach (KeyValuePair<string, string> pair in words)
            {
                sb.Append("  ").Append(Quote(pair.Key)).Append(": ").Append(Quote(pair.Value));
                sb.Append(++n < words.Count ? ",\n" : "\n");
            }

            return sb.Append("}\n").ToString();
        }

        private static string Quote(string s)
        {
            StringBuilder sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default: sb.Append(c); break;
                }
            }

            return sb.Append('"').ToString();
        }
    }
}
