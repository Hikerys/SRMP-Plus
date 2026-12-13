using HarmonyLib;
using Steamworks;
using System.Collections;
using System.Collections.Generic;
using Achievement = AchievementsDirector.Achievement;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(AchievementsDirector), "LateUpdate")]
    internal static class AchievementRecovery
    {
        private static bool pending;

        internal static void RequestCheck()
        {
            pending = true;
        }

        // Let the game evaluate its own trackers and game-mode rules. Never mark
        // an achievement complete based on a network packet or a guessed threshold.
        static void Prefix(AchievementsDirector __instance, IDictionary ___trackers,
            HashSet<Achievement> ___postUpdateAchievementChecks)
        {
            if (!pending || !Globals.GameLoaded || (Globals.IsClient && !Globals.ClientLoaded)
                || ___trackers == null || ___trackers.Count == 0)
                return;

            pending = false;
            foreach (Achievement id in ___trackers.Keys)
            {
                if (!__instance.HasAchievement(id))
                    ___postUpdateAchievementChecks.Add(id);
                else if (!SteamManager.s_UserStatsReceived_Initialized ||
                    (SteamUserStats.GetAchievement(id.ToString(), out bool earned) && !earned))
                    SteamManager.AddAchievement(id);
            }
        }
    }
}
