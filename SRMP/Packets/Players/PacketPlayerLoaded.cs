using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PlayerLoaded)]
    public class PacketPlayerLoaded : Packet
    {
        public byte ID;

        public PacketPlayerLoaded() { }
        public PacketPlayerLoaded(NetIncomingMessage im) { Deserialize(im); }
    }
}
