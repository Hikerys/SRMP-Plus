using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldTime)]
    public class PacketWorldTime : Packet
    {
        public double Time;

        public PacketWorldTime() { }
        public PacketWorldTime(NetIncomingMessage im) { Deserialize(im); }
    }
}
