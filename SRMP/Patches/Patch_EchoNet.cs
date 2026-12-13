using HarmonyLib;
using SRMultiplayer.Networking;
using SRMultiplayer.Packets;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(EchoNet))]
    [HarmonyPatch("ResetSpawnTime")]
    class EchoNet_ResetSpawnTime
    {
        static void Postfix(EchoNet __instance)
        {
            if (!Globals.IsMultiplayer) return;

            var gadget = __instance?.GetComponentInParent<NetworkGadgetSite>();
            if (gadget != null)
            {
                new PacketGadgetEchoNetTime()
                {
                    ID = gadget.Site.id
                }.Send();
            }
        }
    }
}
