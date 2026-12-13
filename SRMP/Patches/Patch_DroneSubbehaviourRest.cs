using HarmonyLib;
using SRMultiplayer.Packets;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(DroneSubbehaviourRest))]
    [HarmonyPatch("OnFirstAction")]
    class DroneSubbehaviourRest_OnFirstAction
    {
        static void Prefix(DroneSubbehaviourRest __instance)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return;

            new PacketDroneActive()
            {
                ID = __instance.drone.droneModel.siteId,
                Enabled = false
            }.Send();
        }
    }

    [HarmonyPatch(typeof(DroneSubbehaviourRest))]
    [HarmonyPatch("OnAction")]
    class DroneSubbehaviourRest_OnAction
    {
        static void Postfix(DroneSubbehaviourRest __instance, ref bool __result)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return;

            if (__result)
            {
                new PacketDroneActive()
                {
                    ID = __instance.drone.droneModel.siteId,
                    Enabled = true
                }.Send();
            }
        }
    }
}
