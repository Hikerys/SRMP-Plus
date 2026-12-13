using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.LandPlotFeederSpeed)]
    public class PacketLandPlotFeederSpeed : Packet
    {
        public string ID;
        public byte Speed;

        public PacketLandPlotFeederSpeed() { }
        public PacketLandPlotFeederSpeed(NetIncomingMessage im) { Deserialize(im); }
    }
}
