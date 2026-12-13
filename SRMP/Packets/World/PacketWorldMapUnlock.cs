using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldMapUnlock)]
    public class PacketWorldMapUnlock : Packet
    {
        public byte Zone;

        public PacketWorldMapUnlock() { }
        public PacketWorldMapUnlock(NetIncomingMessage im) { Deserialize(im); }
    }
}
