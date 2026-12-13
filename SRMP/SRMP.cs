using SRMultiplayer.Networking;
using SRMultiplayer.Packets;
using System;
using System.IO;
using System.Linq;
#if SRML
using System.Reflection;
using HarmonyLib;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace SRMultiplayer
{
    public class SRMP : SRSingleton<SRMP>
    {
        public static string ModDataPath { get { return Path.Combine(Application.dataPath, "..", "SRMP"); } }

        internal const string AnimationHash = "2c1286d4712acec15e7ab2dd0aa89f27d8299589866c3d3bd677855be619e08f";
        private float m_LastTimeSync;

        /// <summary>
        /// Acts as the initializer for the Mod
        /// </summary>
        public override void Awake()
        {
            base.Awake();

            SceneManager.activeSceneChanged += SceneManager_activeSceneChanged;
            Application.logMessageReceived += Application_logMessageReceived;

            LoadAnimations();
        }

        private static void LoadAnimations()
        {
            // The player supplies the original animation bundle locally.
            try
            {
                var bytes = File.ReadAllBytes(Path.Combine(ModDataPath, "srmultiplayer.dat"));
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    if (BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant() != AnimationHash)
                        throw new InvalidDataException("Unexpected animation bundle.");
                }
                var bundle = AssetBundle.LoadFromMemory(bytes);
                if (bundle == null) throw new InvalidDataException("Unable to load animation bundle.");
                try { Globals.BeatrixController = bundle.LoadAsset<RuntimeAnimatorController>("Controller"); }
                finally { bundle.Unload(false); }
            }
            catch (Exception error)
            {
                Log("Animation setup failed. Close the game and run the SRMP+ installer again. " + error.Message);
            }
        }

        private void Application_logMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception)
            {
                Log(condition);
                if (!string.IsNullOrEmpty(stackTrace))
                    Log(stackTrace);
            }
        }

        public override void OnDestroy()
        {
            SceneManager.activeSceneChanged -= SceneManager_activeSceneChanged;
            Application.logMessageReceived -= Application_logMessageReceived;
            m_LogWriter?.Dispose();
            m_LogWriter = null;
            base.OnDestroy();
        }

        private void Update()
        {
            if (!Globals.GameLoaded || !Globals.IsServer || Time.time - m_LastTimeSync <= 30) return;
            m_LastTimeSync = Time.time;
            new PacketWorldTime { Time = SRSingleton<SceneContext>.Instance.TimeDirector.WorldTime() }.Send();
        }

        /// <summary>
        /// Handle scene changed events triggered by the game
        /// </summary>
        /// <param name="from">Scene previously</param>
        /// <param name="to">New Scene</param>
        private void SceneManager_activeSceneChanged(Scene from, Scene to)
        {
            // trigger handlers for returning or going to the main menu
            if (to.buildIndex == 2)
            {
                if (from.buildIndex == 3)
                    Patches.PauseMenu_Quit.CloseMultiplayerSession();
                OnMainMenuLoaded();
            }
            // trigger handlers for loading the game
            else if (to.buildIndex == 3) OnGameLoaded();
        }

        /// <summary>
        /// Handle user changing to the main menu, whether it is start up or from saving/ being kicked out of the game
        /// </summary>
        private void OnMainMenuLoaded()
        {
            // Clear session state before the next game.
            Globals.LocalID = 0;
            Globals.CurrentGameName = null;
            Globals.GameLoaded = false;
            Globals.ClientLoaded = false;
            Globals.HandlePacket = false;
            Globals.LocalPlayer = null;
            Globals.Audios.Clear();
            Globals.Actors.Clear();
            Globals.Regions.Clear();
            Globals.LandPlots.Clear();
            Globals.SpawnResources.Clear();
            Globals.FXPrefabs.Clear();
            Globals.AccessDoors.Clear();
            Globals.Gordos.Clear();
            Globals.PuzzleSlots.Clear();
            Globals.Switches.Clear();
            Globals.GadgetSites.Clear();
            Globals.Spawners.Clear();
            Globals.TreasurePods.Clear();
            Globals.ExchangeAcceptors.Clear();
            Globals.FireColumns.Clear();
            Globals.Kookadobas.Clear();
            Globals.LemonTrees.Clear();
            Globals.Nutcrackers.Clear();
            Globals.RaceTriggers.Clear();
            NetworkAmmo.All.Clear();

            // clean up any lingering players in the global list
            foreach (var player in Globals.Players.Values.ToList())
            {
                if (player != null && player.gameObject != null)
                {
                    Destroy(player.gameObject);
                }
            }
            Globals.Players.Clear();

            // reset the chat
            ChatUI.Instance.Clear();
        }

        /// <summary>
        /// Handle the user loading into the multiplayer game
        /// </summary>
        private void OnGameLoaded()
        {
            System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();
            stopwatch.Start();

            var ranchui = Resources.FindObjectsOfTypeAll<RanchHouseUI>().FirstOrDefault();
            if (ranchui != null)
            {
                Globals.BeatrixModel = Instantiate(ranchui.beatrixPrefab.transform.GetChild(1).GetChild(0).gameObject);
                Globals.BeatrixModel.transform.localScale *= 0.75f;
                Globals.BeatrixModel.SetActive(false);

                Utils.SetLayer(Globals.BeatrixModel, 0);
            }

            foreach (var audio in Resources.FindObjectsOfTypeAll<SECTR_AudioCue>())
            {
                Globals.Audios.TryAdd(audio.name, audio);
            }

            var splashOnTrigger = GameObject.FindObjectOfType<SplashOnTrigger>();
            Globals.FXPrefabs.TryAdd(splashOnTrigger.playerSplashFX.name, splashOnTrigger.playerSplashFX);
            Globals.FXPrefabs.TryAdd(splashOnTrigger.splashFX.name, splashOnTrigger.splashFX);

            if (Globals.IsClient)
            {
                Globals.LocalPlayer.transform.SetParent(SRSingleton<SceneContext>.Instance.Player.transform, false);
                Globals.LocalPlayer.HasLoaded = true;
                foreach (var player in Globals.Players.Values.ToList())
                {
                    if (player.HasLoaded)
                    {
                        player.Spawn();
                    }
                }
                new PacketPlayerLoaded().Send(Lidgren.Network.NetDeliveryMethod.ReliableOrdered);
                Log("\"PacketPlayerLoaded\" Has been sent to server successfully!");
            }
            else
            {
                Globals.CurrentGameName = null;
            }

            Globals.PauseState = PauseState.Playing;
            Globals.GameLoaded = true;
            Patches.AchievementRecovery.RequestCheck();

            stopwatch.Stop();
            Log($"Loaded the game in {stopwatch.ElapsedMilliseconds}ms");
        }

        private static StreamWriter m_LogWriter;

        public static void Log(string msg, string prefix = null)
        {
            if (m_LogWriter == null)
            {
                string folder = Path.Combine(ModDataPath, "Logs");
                Directory.CreateDirectory(folder);
                string name = $"log-{DateTime.Now:yyyy-MM-dd_HH-mm-ss-fff}.txt";
                m_LogWriter = new StreamWriter(Path.Combine(folder, name), true) { AutoFlush = true };
            }
            string channel = prefix == null ? "" : "[" + prefix + "]";
            string text = $"[{DateTime.Now:HH:mm:ss}]{channel} {msg}";
            Debug.Log(ConsoleFilter.Prefix + text);
            m_LogWriter.WriteLine(text);
        }

#if SRML
        public static void CompatPatch(Harmony harmony, string className, string methodName, Type patchType)
        {
            Type ogType = AccessTools.TypeByName(className);
            MethodInfo ogMethod = AccessTools.Method(ogType, methodName);

            HarmonyMethod prefix = null;
            MethodInfo prefixInfo = patchType.GetMethod("Prefix");

            if (prefixInfo != null)
                prefix = new HarmonyMethod(prefixInfo);

            HarmonyMethod postfix = null;
            MethodInfo postfixInfo = patchType.GetMethod("Postfix");

            if (postfixInfo != null)
                postfix = new HarmonyMethod(postfixInfo);

            harmony.Patch(ogMethod, prefix, postfix);
        }
#endif
    }
}
