using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.ActorDestroy)]
    public class PacketActorDestroy : Packet
    {
        public int ID;

        public PacketActorDestroy() { }
        public PacketActorDestroy(NetIncomingMessage im) { Deserialize(im); }
    }
}
