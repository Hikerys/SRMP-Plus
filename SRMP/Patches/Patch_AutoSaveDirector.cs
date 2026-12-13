using HarmonyLib;
using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SRMultiplayer.Patches
{
    internal static class MultiplayerSave
    {
        private static bool saving;
        internal static bool PositionSaveFailed { get; set; }

        internal static void Checkpoint(string reason)
        {
            if (saving || !Globals.GameLoaded || !Globals.IsMultiplayer ||
                (Globals.IsClient && !Globals.ClientLoaded)) return;
            saving = true;
            try
            {
                var director = SRSingleton<GameContext>.Instance.AutoSaveDirector;
                if (director.IsLoadingGame() || !director.SaveAllNow())
                    throw new IOException("The game did not complete the save.");
                SRMP.Log("Save completed: " + reason, "SAVE");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SRMP+] Save failed on " + reason + ": " + e);
                if (Globals.IsClient) SaveInventorySafely();
            }
            finally
            {
                saving = false;
            }
        }

        internal static void SaveInventorySafely()
        {
            try { GuestInventory.Save(); }
            catch (Exception e)
            {
                Debug.LogWarning("[SRMP+] Guest inventory save failed: " + e);
                if (ChatUI.Instance != null)
                    ChatUI.Instance.AddSystemMessage("Не удалось сохранить вакпак. Проверьте свободное место на диске.");
            }
        }
    }

    // Finish saving the farm and profile even if a sidecar fails. A manual quit
    // must not unload the scene when one of the files still needs a retry.
    [HarmonyPatch(typeof(AutoSaveDirector), "SaveAllNow")]
    class VerifyMultiplayerSave
    {
        static void Prefix() => MultiplayerSave.PositionSaveFailed = false;

        static void Postfix(ref bool __result)
        {
            if (Globals.IsServer && MultiplayerSave.PositionSaveFailed)
                __result = false;
        }
    }

    [HarmonyPatch(typeof(AutoSaveDirector), "SaveGame")]
    class AutoSaveDirector_SaveGame
    {
        static bool Prefix()
        {
            // The game can receive OnApplicationQuit after the session has shut down.
            // Never write a guest's temporary world into the single-player saves.
            if (Globals.IsServer) return true;
            if (!Globals.IsClient && Globals.CurrentGameName == null) return true;
            if (Globals.IsClient && Globals.GameLoaded && Globals.ClientLoaded)
            {
                // SaveAllNow handles IO errors and keeps a manual quit in the game.
                GuestInventory.Save();
                SRMP.Log("Guest inventory saved and verified.", "SAVE");
            }
            return false;
        }

        static void Postfix()
        {
            if (!Globals.IsServer || !Globals.GameLoaded) return;
            foreach (var player in Globals.Players.Values.ToArray())
            {
                if (player == null || !player.HasLoaded || player.UUID == Guid.Empty) continue;
                try { player.Save(); }
                catch (Exception error)
                {
                    MultiplayerSave.PositionSaveFailed = true;
                    Debug.LogWarning($"[SRMP+] Could not save player {player.ID} separately: {error.Message}");
                    ChatUI.Instance.AddSystemMessage("Не удалось сохранить позицию игрока {0}.", player.Username);
                }
            }
        }
    }

    // Standalone uses FileStorageProvider. Read back the exact file just written,
    // before SaveAllNow returns success or the game prunes older snapshots.
    [HarmonyPatch(typeof(FileStorageProvider), "StoreGameData")]
    class VerifyWorldSave
    {
        static void Postfix(FileStorageProvider __instance, string __2, MemoryStream __3)
        {
            if (!Globals.IsServer) return;
            Verify(__3, stream => __instance.GetGameData(__2, stream), "world");
        }

        internal static void Verify(MemoryStream expected, Action<MemoryStream> read, string name)
        {
            using (var actual = new MemoryStream())
            {
                read(actual);
                if (expected.Length == 0 || !actual.ToArray().SequenceEqual(expected.ToArray()))
                    throw new IOException("Could not verify " + name + " after saving.");
            }
        }
    }

    [HarmonyPatch(typeof(FileStorageProvider), "StoreProfileData")]
    class VerifyProfileSave
    {
        static void Postfix(FileStorageProvider __instance, MemoryStream __0)
        {
            if (Globals.IsMultiplayer)
                VerifyWorldSave.Verify(__0, __instance.GetProfileData, "profile");
        }
    }

    [HarmonyPatch(typeof(FileStorageProvider), "StoreSettingsData")]
    class VerifySettingsSave
    {
        static void Postfix(FileStorageProvider __instance, MemoryStream __0)
        {
            if (Globals.IsMultiplayer)
                VerifyWorldSave.Verify(__0, __instance.GetSettingsData, "settings");
        }
    }
}
