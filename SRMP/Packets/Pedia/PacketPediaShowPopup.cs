using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PediaShowPopup)]
    public class PacketPediaShowPopup : Packet
    {
        public ushort ID;

        public PacketPediaShowPopup() { }
        public PacketPediaShowPopup(NetIncomingMessage im) { Deserialize(im); }
    }
}
