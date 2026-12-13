using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GadgetSpend)]
    public class PacketGadgetSpend : Packet
    {
        public ushort ID;

        public PacketGadgetSpend() { }
        public PacketGadgetSpend(NetIncomingMessage im) { Deserialize(im); }
    }
}
