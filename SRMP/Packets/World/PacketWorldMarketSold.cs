using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldMarketSold)]
    public class PacketWorldMarketSold : Packet
    {
        public ushort Ident;
        public int Count;

        public PacketWorldMarketSold() { }
        public PacketWorldMarketSold(NetIncomingMessage im) { Deserialize(im); }
    }
}
