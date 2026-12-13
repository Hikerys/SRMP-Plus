using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.RegionChange)]
    public class PacketRegionChange : Packet
    {
        public int ID;
        public bool Load;

        public PacketRegionChange() { }
        public PacketRegionChange(NetIncomingMessage im) { Deserialize(im); }
    }
}
