using HarmonyLib;
using SRMultiplayer.Networking;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(SpawnResource))]
    [HarmonyPatch("Update")]
    class SpawnResource_Update
    {
        static bool Prefix(SpawnResource __instance)
        {
            if (!Globals.IsMultiplayer) return true;

            var netSpawnResource = __instance.GetComponent<NetworkSpawnResource>();
            if (netSpawnResource != null && netSpawnResource.LandPlot != null)
            {
                return netSpawnResource.LandPlot.IsLocal;
            }
            return (netSpawnResource != null && netSpawnResource.IsLocal);
        }
    }

    [HarmonyPatch(typeof(SpawnResource))]
    [HarmonyPatch("UpdateToTime")]
    class SpawnResource_UpdateToTime
    {
        static bool Prefix(SpawnResource __instance)
        {
            // PhaseSiteDirector ticks inactive lemon trees, even before Awake has
            // registered their model. This also happens after the client disconnects.
            if (__instance.model == null || __instance.ambianceDir == null) return false;

            if (!Globals.IsMultiplayer || Globals.HandlePacket) return true;

            var netSpawnResource = __instance.GetComponent<NetworkSpawnResource>();
            if (netSpawnResource != null && netSpawnResource.LandPlot != null)
            {
                return netSpawnResource.LandPlot.IsLocal;
            }
            return (netSpawnResource != null && netSpawnResource.IsLocal);
        }
    }
}
