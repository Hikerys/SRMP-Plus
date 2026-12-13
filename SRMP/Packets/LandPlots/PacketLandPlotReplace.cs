using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.LandPlotReplace)]
    public class PacketLandPlotReplace : Packet
    {
        public string ID;
        public byte Type;

        public PacketLandPlotReplace() { }
        public PacketLandPlotReplace(NetIncomingMessage im) { Deserialize(im); }
    }
}
