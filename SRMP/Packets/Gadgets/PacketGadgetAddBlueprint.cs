using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GadgetAddBlueprint)]
    public class PacketGadgetAddBlueprint : Packet
    {
        public ushort ID;

        public PacketGadgetAddBlueprint() { }
        public PacketGadgetAddBlueprint(NetIncomingMessage im) { Deserialize(im); }
    }
}
