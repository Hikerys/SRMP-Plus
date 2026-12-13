using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GadgetRemove)]
    public class PacketGadgetRemove : Packet
    {
        public string ID;

        public PacketGadgetRemove() { }
        public PacketGadgetRemove(NetIncomingMessage im) { Deserialize(im); }
    }
}
