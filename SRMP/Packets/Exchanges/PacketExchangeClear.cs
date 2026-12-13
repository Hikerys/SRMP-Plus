using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.ExchangeClear)]
    public class PacketExchangeClear : Packet
    {
        public byte Type;

        public PacketExchangeClear() { }
        public PacketExchangeClear(NetIncomingMessage im) { Deserialize(im); }
    }
}
