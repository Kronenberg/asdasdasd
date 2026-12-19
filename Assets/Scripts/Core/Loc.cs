using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.Core
{
    public enum Lang { En, He }

    /// <summary>A text in every language, as stored in the data files: { "en": "...", "he": "..." }.</summary>
    [Serializable]
    public class LocText
    {
        public string en;
        public string he;

        /// <summary>The text in the current language (English if the translation is missing).</summary>
        public string Get() => Loc.Current == Lang.He && !string.IsNullOrEmpty(he) ? he : en ?? "";

        public override string ToString() => Get();
    }

    /// <summary>
    /// Languages. UI texts live in Resources/Localization/strings.json (key + every language side by side),
    /// game content in Resources/Data/*.json. The chosen language is remembered between launches.
    /// </summary>
    [AutoStaticsCleanup] // the table is reloaded on every Play
    public static partial class Loc
    {
        const string PrefKey = "language";

        [Serializable]
        class Entry
        {
            public string key;
            public string en;
            public string he;
        }

        [Serializable]
        class Table
        {
            public Entry[] entries;
        }

        static Dictionary<string, Entry> table;
        static Lang? current;

        /// <summary>Raised after the language changes (screens rebuild themselves).</summary>
        public static event Action Changed;

        public static Lang Current
        {
            get
            {
                if (current == null) current = (Lang)PlayerPrefs.GetInt(PrefKey, (int)Lang.He); // Hebrew by default
                return current.Value;
            }
        }

        /// <summary>Hebrew is written right to left.</summary>
        public static bool Rtl => Current == Lang.He;

        public static void Set(Lang lang)
        {
            if (lang == Current) return;
            current = lang;
            PlayerPrefs.SetInt(PrefKey, (int)lang);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>UI text by key; the key itself is shown if it is missing, so gaps are easy to spot.</summary>
        public static string T(string key)
        {
            if (table == null) Load();
            if (!table.TryGetValue(key, out var e)) return key;
            return Current == Lang.He && !string.IsNullOrEmpty(e.he) ? e.he : e.en;
        }

        /// <summary>UI text with values: T("found", planetName) for "You found {0}!".</summary>
        public static string T(string key, params object[] args)
        {
            var format = T(key);
            try { return string.Format(format, args); }
            catch (FormatException) { return format; }
        }

        static void Load()
        {
            table = new Dictionary<string, Entry>();
            var asset = Resources.Load<TextAsset>("Localization/strings");
            if (asset == null)
            {
                Debug.LogWarning("Localization/strings.json not found");
                return;
            }
            var data = JsonUtility.FromJson<Table>(asset.text);
            if (data?.entries == null) return;
            foreach (var e in data.entries)
                if (!string.IsNullOrEmpty(e.key)) table[e.key] = e;
        }

        /// <summary>Parses "#RRGGBB" from the data files.</summary>
        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;
        }
    }
}
