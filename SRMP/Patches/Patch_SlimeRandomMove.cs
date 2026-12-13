using HarmonyLib;
using SRMultiplayer.Networking;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(SlimeRandomMove))]
    [HarmonyPatch("Action")]
    class SlimeRandomMove_Action
    {
        static bool Prefix(SlimeRandomMove __instance)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return true;

            var netActor = __instance.GetComponent<NetworkActor>();
            return (netActor != null && netActor.IsLocal);
        }
    }
}
