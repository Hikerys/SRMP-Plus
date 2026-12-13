using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.ActorReproduceTime)]
    public class PacketActorReproduceTime : Packet
    {
        public int ID;
        public double Time;

        public PacketActorReproduceTime() { }
        public PacketActorReproduceTime(NetIncomingMessage im) { Deserialize(im); }
    }
}
