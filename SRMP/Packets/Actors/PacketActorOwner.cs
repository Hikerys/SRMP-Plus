using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.ActorOwner)]
    public class PacketActorOwner : Packet
    {
        public int ID;
        public byte Owner;

        public PacketActorOwner() { }
        public PacketActorOwner(NetIncomingMessage im) { Deserialize(im); }
    }
}
