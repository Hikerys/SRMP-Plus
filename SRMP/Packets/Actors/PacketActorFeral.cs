using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.ActorFeral)]
    public class PacketActorFeral : Packet
    {
        public int ID;
        public bool Feral;
        public bool Deagitate;

        public PacketActorFeral() { }
        public PacketActorFeral(NetIncomingMessage im) { Deserialize(im); }
    }
}
