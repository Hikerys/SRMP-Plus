using HarmonyLib;
using SRMultiplayer.Packets;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(DroneStationBattery))]
    [HarmonyPatch("AddLiquid")]
    class DroneStationBattery_AddLiquid
    {
        static void Prefix(DroneStationBattery __instance)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return;

            new PacketDroneLiquid()
            {
                ID = __instance.droneModel.siteId
            }.Send();
        }
    }
}
