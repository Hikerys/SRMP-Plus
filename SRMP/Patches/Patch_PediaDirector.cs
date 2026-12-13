using HarmonyLib;
using Lidgren.Network;
using SRMultiplayer.Networking;
using SRMultiplayer.Packets;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(PediaDirector), "MaybeShowPopup", new[] { typeof(PediaDirector.Id) })]
    class PediaDirector_MaybeShowPopup
    {
        static void Prefix(PediaDirector __instance, PediaDirector.Id id)
        {
            if (!Globals.IsMultiplayer || !Globals.GameLoaded || !Globals.ClientLoaded || __instance.IsUnlocked(id))
                return;

            if (Globals.IsServer)
                NetworkServer.Instance.Discoveries.Track(id);
            if (!Globals.HandlePacket)
                new PacketPediaShowPopup { ID = (ushort)id }.Send(NetDeliveryMethod.ReliableOrdered);
        }

        static void Postfix(PediaDirector __instance, PediaDirector.Id id)
        {
            // Some game modes add the entry directly without calling PediaModel.Unlock.
            if (Globals.IsServer && __instance.IsUnlocked(id))
                NetworkServer.Instance.Discoveries.Announce(id);
        }
    }
}
