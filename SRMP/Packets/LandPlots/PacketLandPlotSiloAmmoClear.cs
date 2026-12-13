using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.LandPlotSiloAmmoClear)]
    public class PacketLandPlotSiloAmmoClear : Packet
    {
        public string ID;
        public byte Type;
        public int Slot;

        public PacketLandPlotSiloAmmoClear() { }
        public PacketLandPlotSiloAmmoClear(NetIncomingMessage im) { Deserialize(im); }
    }
}
