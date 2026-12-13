using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GadgetSnareAttach)]
    public class PacketGadgetSnareAttach : Packet
    {
        public string ID;
        public ushort Ident;

        public PacketGadgetSnareAttach() { }
        public PacketGadgetSnareAttach(NetIncomingMessage im) { Deserialize(im); }
    }
}
