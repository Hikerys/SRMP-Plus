using HarmonyLib;
using Lidgren.Network;
using MonomiPark.SlimeRancher.DataModel;
using SRMultiplayer.Networking;
using SRMultiplayer.Packets;
using System.Collections.Generic;
using System.Linq;

namespace SRMultiplayer
{
    // One instance per host session. A popup may be queued long before Unlock runs.
    internal sealed class PediaDiscoveries
    {
        private readonly Dictionary<PediaDirector.Id, string> pending = new Dictionary<PediaDirector.Id, string>();

        internal void Track(PediaDirector.Id id)
        {
            if (!pending.ContainsKey(id))
                pending.Add(id, NetworkHandlerServer.PacketSender?.Username ?? Globals.Username);
        }

        internal void Announce(PediaDirector.Id id)
        {
            if (!pending.TryGetValue(id, out var username)) return;
            pending.Remove(id);
            var bundle = SRSingleton<GameContext>.Instance.MessageDirector.GetBundle("pedia");
            string key = "t." + id.ToString().ToLowerInvariant();
            if (bundle != null && bundle.Exists(key))
                ChatUI.Instance.BroadcastDiscovery(username, id, bundle.Get(key));
        }
    }
}

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(PediaModel), "Unlock")]
    class PediaModel_Unlock
    {
        static void Prefix(PediaModel __instance, PediaDirector.Id[] ids)
        {
            if (!Globals.IsMultiplayer || !Globals.GameLoaded || !Globals.ClientLoaded) return;

            if (Globals.IsServer)
                foreach (var id in ids)
                    if (!__instance.unlocked.Contains(id))
                        NetworkServer.Instance.Discoveries.Track(id);

            if (Globals.HandlePacket) return;
            new PacketPediaUnlock
            {
                IDs = ids.Select(i => (ushort)i).ToList()
            }.Send(NetDeliveryMethod.ReliableOrdered);
        }

        static void Postfix(PediaModel __instance, PediaDirector.Id[] ids)
        {
            if (!Globals.IsServer) return;
            foreach (var id in ids)
                if (__instance.unlocked.Contains(id))
                    NetworkServer.Instance.Discoveries.Announce(id);
        }
    }
}
