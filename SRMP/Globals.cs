using SRMultiplayer.Networking;
using System;
using System.Collections.Generic;
using SRMultiplayer.Enums;
using UnityEngine;

namespace SRMultiplayer
{
    public static class Globals
    {
        public const string DisplayVersion = "26.12.10";
        public static readonly int Version = EncodeVersion(DisplayVersion);

        // Reserve 16 bits for the monthly counter following the year and month.
        internal static int EncodeVersion(string value)
        {
            var parts = System.Version.Parse(value);
            return ((parts.Major * 100 + parts.Minor) << 16) | parts.Build;
        }

        internal static string FormatVersion(int value)
        {
            if (value == 30000) return "legacy";
            int period = value >> 16;
            return $"{period / 100:D2}.{period % 100}.{value & 65535}";
        }

        public static UserData UserData;
        public static GameObject BeatrixModel;
        public static RuntimeAnimatorController BeatrixController;
        public static Dictionary<byte, NetworkPlayer> Players = new Dictionary<byte, NetworkPlayer>();
        public static string Username;

        public static string ServerCode => MultiplayerSession.Instance?.ServerCode ?? string.Empty;
        public static byte LocalID;
        public static NetworkPlayer LocalPlayer;
        public static bool HandlePacket;
        public static Guid PartyID;
        public static bool IsClient { get { return NetworkClient.Instance?.Status == NetworkClientStatus.Connected; } }
        public static bool IsServer { get { return NetworkServer.Instance?.status == NetworkServer.ServerStatus.Running; } }
        public static bool IsMultiplayer { get { return IsClient || IsServer; } }
        public static bool GameLoaded;
        public static bool ClientLoaded;
        public static string CurrentGameName;
        public static PauseState PauseState;
        public static Dictionary<string, SECTR_AudioCue> Audios = new Dictionary<string, SECTR_AudioCue>();
        public static Dictionary<int, NetworkActor> Actors = new Dictionary<int, NetworkActor>();
        public static Dictionary<int, NetworkRegion> Regions = new Dictionary<int, NetworkRegion>();
        public static Dictionary<string, NetworkLandplot> LandPlots = new Dictionary<string, NetworkLandplot>();
        public static Dictionary<string, GameObject> FXPrefabs = new Dictionary<string, GameObject>();
        public static Dictionary<string, NetworkAccessDoor> AccessDoors = new Dictionary<string, NetworkAccessDoor>();
        public static Dictionary<string, NetworkGordo> Gordos = new Dictionary<string, NetworkGordo>();
        public static Dictionary<int, NetworkSpawnResource> SpawnResources = new Dictionary<int, NetworkSpawnResource>();
        public static Dictionary<string, NetworkPuzzleSlot> PuzzleSlots = new Dictionary<string, NetworkPuzzleSlot>();
        public static Dictionary<string, NetworkWorldStateMasterSwitch> Switches = new Dictionary<string, NetworkWorldStateMasterSwitch>();
        public static Dictionary<string, NetworkGadgetSite> GadgetSites = new Dictionary<string, NetworkGadgetSite>();
        public static Dictionary<int, NetworkDirectedActorSpawner> Spawners = new Dictionary<int, NetworkDirectedActorSpawner>();
        public static Dictionary<string, NetworkTreasurePod> TreasurePods = new Dictionary<string, NetworkTreasurePod>();
        public static Dictionary<int, NetworkExchangeAcceptor> ExchangeAcceptors = new Dictionary<int, NetworkExchangeAcceptor>();
        public static Dictionary<int, NetworkFireColumn> FireColumns = new Dictionary<int, NetworkFireColumn>();
        public static Dictionary<int, NetworkKookadobaPatchNode> Kookadobas = new Dictionary<int, NetworkKookadobaPatchNode>();
        public static Dictionary<int, NetworkNutcracker> Nutcrackers = new Dictionary<int, NetworkNutcracker>();
        public static Dictionary<int, NetworkRaceTrigger> RaceTriggers = new Dictionary<int, NetworkRaceTrigger>();
        public static List<string> LemonTrees = new List<string>();

        /// <summary>Lists active mods, excluding support libraries and ignored assemblies.</summary>
        public static List<string> Mods
        {
            get
            {
                List<string> mods = new List<string>();
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                foreach (var assembly in assemblies)
                {
                    if (
                        // Main
                        !assembly.GetName().Name.Contains("Unity") && !assembly.GetName().Name.Contains("InControl") && !assembly.GetName().Name.Contains("DOTween") &&
                        !assembly.GetName().Name.Contains("mscorlib") && !assembly.GetName().Name.Contains("System") && !assembly.GetName().Name.Contains("Assembly-CSharp") &&
                        !assembly.GetName().Name.Contains("Logger") && !assembly.GetName().Name.Contains("Mono.") && !assembly.GetName().Name.Contains("Harmony") &&
                        !assembly.GetName().Name.Equals("SRML") && !assembly.GetName().Name.Equals("SRML.Editor") && !assembly.GetName().Name.Equals("Newtonsoft.Json") &&
                        !assembly.GetName().Name.Equals("INIFileParser") && !assembly.GetName().Name.Equals("SRMultiplayer") && !assembly.GetName().Name.Contains("Microsoft.") &&
                        !assembly.GetName().Name.Equals("SRMP") && !assembly.GetName().Name.Equals("XGamingRuntime") && !assembly.GetName().Name.Contains("MonoMod") &&

                        // Unity Explorer (Debugging)
                        !assembly.GetName().Name.Equals("UniverseLib.Mono") && !assembly.GetName().Name.Contains("eval-") && !assembly.GetName().Name.Equals("Tomlet") &&
                        !assembly.GetName().Name.Equals("mcs")

                        // Ignored Mods
                        && !UserData.IgnoredMods.Contains(assembly.GetName().Name))
                    {
                        mods.Add(assembly.GetName().Name);
                    }
                }
                return mods;
            }
        }

        public static void TryAdd<TK, TV>(this Dictionary<TK, TV> dict, TK key, TV value)
        {
            if (dict.ContainsKey(key))
                return;
            dict.Add(key, value);
        }

        public static bool NicknamesModInstalled => Mods.Contains("Nicknames");
    }
}
