using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PlayerLeft)]
    public class PacketPlayerLeft : Packet
    {
        public byte ID;

        public PacketPlayerLeft() { }
        public PacketPlayerLeft(NetIncomingMessage im) { Deserialize(im); }
    }
}
