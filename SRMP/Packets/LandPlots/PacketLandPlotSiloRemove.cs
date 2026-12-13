using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.LandPlotSiloRemove)]
    public class PacketLandPlotSiloRemove : Packet
    {
        public string ID;
        public ushort Ident;
        public int Slot;
        public byte SiloType;
        public byte CatcherType;

        public PacketLandPlotSiloRemove() { }
        public PacketLandPlotSiloRemove(NetIncomingMessage im) { Deserialize(im); }
    }
}
