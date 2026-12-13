using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.LandPlotAsh)]
    public class PacketLandPlotAsh : Packet
    {
        public string ID;
        public float Amount;

        public PacketLandPlotAsh() { }
        public PacketLandPlotAsh(NetIncomingMessage im) { Deserialize(im); }
    }
}
