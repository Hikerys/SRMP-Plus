using Lidgren.Network;
using System;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PlayerChat)]
    public class PacketPlayerChat : Packet
    {
        public string message;

        // Non-public fields stay out of the legacy reflection codec.
        internal PediaDirector.Id? DiscoveryId;
        internal string Discoverer;

        public override void Serialize(NetOutgoingMessage om)
        {
            base.Serialize(om);
            if (!DiscoveryId.HasValue) return;
            om.Write((int)DiscoveryId.Value);
            om.Write(Discoverer);
        }

        public override void Deserialize(NetIncomingMessage im)
        {
            base.Deserialize(im);
            // Only a host may announce a discovery. Never forward a guest's metadata.
            if (!Globals.IsClient || im.Position == im.LengthBits) return;
            var id = (PediaDirector.Id)im.ReadInt32();
            var name = im.ReadString();
            if (Enum.IsDefined(typeof(PediaDirector.Id), id) && Networking.MultiplayerSession.ValidName(name))
            {
                DiscoveryId = id;
                Discoverer = name;
            }
        }

        public PacketPlayerChat() { }
        public PacketPlayerChat(NetIncomingMessage im) { Deserialize(im); }
    }
}
