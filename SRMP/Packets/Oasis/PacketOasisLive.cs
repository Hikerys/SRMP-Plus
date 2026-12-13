using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.OasisLive)]
    public class PacketOasisLive : Packet
    {
        public string ID;

        public PacketOasisLive() { }
        public PacketOasisLive(NetIncomingMessage im) { Deserialize(im); }
    }
}
