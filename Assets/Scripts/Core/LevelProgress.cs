using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.Core
{
    /// <summary>
    /// Stars earned on map levels, kept in PlayerPrefs ("stars.&lt;level key&gt;").
    /// A map calls Begin(key) before it starts a level; UIKit.ShowResult reports the stars of that level.
    /// </summary>
    [AutoStaticsCleanup] // the level being played is forgotten on every Play
    public static partial class LevelProgress
    {
        static string active;

        public static void Begin(string key) => active = key;
        public static void End() => active = null;

        public static int Stars(string key) => PlayerPrefs.GetInt("stars." + key, 0);

        public static void Clear(string key) => PlayerPrefs.DeleteKey("stars." + key);

        /// <summary>Keeps the best result of the level being played (nothing when no map level is active).</summary>
        public static void Report(int stars)
        {
            if (string.IsNullOrEmpty(active) || stars <= Stars(active)) return;
            PlayerPrefs.SetInt("stars." + active, Mathf.Clamp(stars, 0, 3));
            PlayerPrefs.Save();
        }
    }
}
