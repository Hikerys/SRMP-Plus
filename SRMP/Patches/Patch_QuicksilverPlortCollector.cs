using HarmonyLib;
using SRMultiplayer.Networking;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(QuicksilverPlortCollector))]
    [HarmonyPatch("Update")]
    class QuicksilverPlortCollector_Update
    {
        static bool Prefix(QuicksilverPlortCollector __instance)
        {
            if (!Globals.IsMultiplayer) return true;

            var netActor = __instance.GetComponent<NetworkActor>();
            return (netActor != null && netActor.IsLocal);
        }
    }
}
