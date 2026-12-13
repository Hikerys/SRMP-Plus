using HarmonyLib;
using SRMultiplayer.Networking;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(DroneProgram))]
    [HarmonyPatch("Action")]
    class DroneProgram_Action
    {
        static bool Prefix(DroneProgram __instance)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return true;

            var netDrone = __instance.GetComponentInParent<NetworkDrone>();
            return (netDrone != null && netDrone.IsLocal);
        }
    }
}
