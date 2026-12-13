using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GadgetEchoNetTime)]
    public class PacketGadgetEchoNetTime : Packet
    {
        public string ID;

        public PacketGadgetEchoNetTime() { }
        public PacketGadgetEchoNetTime(NetIncomingMessage im) { Deserialize(im); }
    }
}
