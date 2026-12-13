using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PlayerCurrency)]
    public class PacketPlayerCurrency : Packet
    {
        public int Total;
        public int Adjust;
        public short Type;

        public PacketPlayerCurrency() { }
        public PacketPlayerCurrency(NetIncomingMessage im) { Deserialize(im); }
    }
}
