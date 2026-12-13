using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.TreasurePodOpen)]
    public class PacketTreasurePodOpen : Packet
    {
        public string ID;

        public PacketTreasurePodOpen() { }
        public PacketTreasurePodOpen(NetIncomingMessage im) { Deserialize(im); }
    }
}
