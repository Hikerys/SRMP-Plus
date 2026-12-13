using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json;
using SRMultiplayer.Networking;
using UnityEngine;

namespace SRMultiplayer
{
    internal static class Bootstrap
    {
        private static GameObject root;

        internal static bool Load(Harmony harmony)
        {
            if (root != null) return false;

            Directory.CreateDirectory(SRMP.ModDataPath);
            var path = Path.Combine(SRMP.ModDataPath, "userdata.json");
            if (File.Exists(path))
            {
                Globals.UserData = JsonConvert.DeserializeObject<UserData>(File.ReadAllText(path));
                if (Globals.UserData.IgnoredMods == null)
                    Globals.UserData.IgnoredMods = new List<string>();
            }
            else
            {
                Globals.UserData = new UserData
                {
                    UUID = Guid.NewGuid(),
                    IgnoredMods = new List<string>()
                };
                File.WriteAllText(path, JsonConvert.SerializeObject(Globals.UserData));
            }

            SRMP.Log($"Loading SRMP+ {Globals.DisplayVersion} by Hikerys");
            root = new GameObject("SRMP+");
            root.AddComponent<SRMP>();
            root.AddComponent<MultiplayerUI>();
            root.AddComponent<ChatUI>();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-srmpConsole") >= 0)
                root.AddComponent<SRMPConsole>();
            root.AddComponent<MultiplayerSession>();
            UnityEngine.Object.DontDestroyOnLoad(root);

            harmony.PatchAll(Assembly.GetExecutingAssembly());
            Application.runInBackground = true;
            return true;
        }
    }
}
