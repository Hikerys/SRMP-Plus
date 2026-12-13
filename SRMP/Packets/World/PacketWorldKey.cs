using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldKey)]
    public class PacketWorldKey : Packet
    {
        public bool Added;

        public PacketWorldKey() { }
        public PacketWorldKey(NetIncomingMessage im) { Deserialize(im); }
    }
}
