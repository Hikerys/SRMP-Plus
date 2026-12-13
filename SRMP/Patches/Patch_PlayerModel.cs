using HarmonyLib;
using MonomiPark.SlimeRancher.DataModel;
using SRMultiplayer.Packets;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(PlayerModel))]
    [HarmonyPatch("AddKey")]
    class PlayerModel_AddKey
    {
        static void Postfix()
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return;

            new PacketWorldKey()
            {
                Added = true
            }.Send();
        }
    }
}
