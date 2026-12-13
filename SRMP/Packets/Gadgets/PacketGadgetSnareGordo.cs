using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GadgetSnareGordo)]
    public class PacketGadgetSnareGordo : Packet
    {
        public string ID;
        public ushort Ident;

        public PacketGadgetSnareGordo() { }
        public PacketGadgetSnareGordo(NetIncomingMessage im) { Deserialize(im); }
    }
}
