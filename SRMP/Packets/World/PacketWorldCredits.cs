using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldCredits)]
    public class PacketWorldCredits : Packet
    {
        public PacketWorldCredits() { }
        public PacketWorldCredits(NetIncomingMessage im) { Deserialize(im); }
    }
}
