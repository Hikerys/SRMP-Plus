using HarmonyLib;
using SRMultiplayer.Packets;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(TreasurePod))]
    [HarmonyPatch("Activate")]
    class TreasurePodModel_Activate
    {
        static void Prefix(TreasurePod __instance)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return;

            if (__instance.HasKey())
            {
                var id = __instance.id;

                new PacketTreasurePodOpen()
                {
                    ID = id
                }.Send();
            }
        }
    }
}
