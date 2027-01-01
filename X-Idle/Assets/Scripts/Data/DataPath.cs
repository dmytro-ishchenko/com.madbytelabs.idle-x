using System.IO;
using UnityEngine;

namespace Data
{
    internal static class DataPath
    {
#if AFTER_NARRATIVE_PILOT && !UNITY_EDITOR
        private static readonly string s_corePath = Path.Combine(Application.persistentDataPath, "NarrativePilot");
#else
        private static readonly string s_corePath = Path.Combine(Application.persistentDataPath, "ApplicationCache");
#endif

        public static string UserDataPath
        {
            get
            {
                string combinedPath = Path.Combine(s_corePath, "UserData");
                if (!Directory.Exists(combinedPath))
                    Directory.CreateDirectory(combinedPath);
                return combinedPath;
            }
        }
    }
}
