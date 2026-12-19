using UnityEngine;

namespace Axiom.Core
{
    /// <summary>
    /// Developer switches for testing. They exist only in the Unity editor and in Development builds
    /// (Build Settings → Development Build): a normal build for players never shows the DEV button.
    /// The switches are kept in PlayerPrefs, so they survive restarts.
    /// </summary>
    public static class DevMode
    {
        const string UnlockKey = "dev.unlockAll";

        /// <summary>True in the editor and in Development builds.</summary>
        public static bool Available => Application.isEditor || Debug.isDebugBuild;

        /// <summary>Every level that has a game can be played, in any order.</summary>
        public static bool UnlockAll
        {
            get => Available && PlayerPrefs.GetInt(UnlockKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(UnlockKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
