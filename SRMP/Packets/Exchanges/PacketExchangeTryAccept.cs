using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.ExchangeTryAccept)]
    public class PacketExchangeTryAccept : Packet
    {
        public byte Type;
        public ushort ID;

        public PacketExchangeTryAccept() { }
        public PacketExchangeTryAccept(NetIncomingMessage im) { Deserialize(im); }
    }
}
