using HarmonyLib;
using SRMultiplayer.Networking;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(DestroyOnTouching))]
    [HarmonyPatch("UpdateDestroyTime")]
    class DestroyOnTouching_UpdateDestroyTime
    {
        static bool Prefix(DestroyOnTouching __instance)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return true;

            var entity = __instance.GetComponent<NetworkActor>();
            return (entity != null && entity.IsLocal);
        }
    }
}
