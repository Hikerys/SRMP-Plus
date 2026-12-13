using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.RegionOwner)]
    public class PacketRegionOwner : Packet
    {
        public int ID;
        public byte Owner;

        public PacketRegionOwner() { }
        public PacketRegionOwner(NetIncomingMessage im) { Deserialize(im); }
    }
}
