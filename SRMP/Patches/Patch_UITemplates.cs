using HarmonyLib;
using SRMultiplayer.Packets;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(UITemplates))]
    [HarmonyPatch("CreateCreditsPrefab")]
    class UITemplates_CreateCreditsPrefab
    {
        static void Prefix(bool aboutCredits)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return;

            new PacketWorldCredits().Send();
        }
    }
}
