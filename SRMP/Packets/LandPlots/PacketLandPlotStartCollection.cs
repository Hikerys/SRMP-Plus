using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.LandPlotStartCollection)]
    public class PacketLandPlotStartCollection : Packet
    {
        public string ID;

        public PacketLandPlotStartCollection() { }
        public PacketLandPlotStartCollection(NetIncomingMessage im) { Deserialize(im); }
    }
}
