using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.FireColumnActivate)]
    public class PacketFireColumnActivate : Packet
    {
        public int ID;

        public PacketFireColumnActivate() { }
        public PacketFireColumnActivate(NetIncomingMessage im) { Deserialize(im); }
    }
}
