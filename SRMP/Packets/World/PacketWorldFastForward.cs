using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldFastForward)]
    public class PacketWorldFastForward : Packet
    {
        public double FastForwardTill;

        public PacketWorldFastForward() { }
        public PacketWorldFastForward(NetIncomingMessage im) { Deserialize(im); }
    }
}
