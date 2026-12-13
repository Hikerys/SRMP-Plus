using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GadgetAdd)]
    public class PacketGadgetAdd : Packet
    {
        public ushort ID;

        public PacketGadgetAdd() { }
        public PacketGadgetAdd(NetIncomingMessage im) { Deserialize(im); }
    }
}
