using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldSelectPalette)]
    public class PacketWorldSelectPalette : Packet
    {
        public byte Type;
        public ushort Pal;

        public PacketWorldSelectPalette() { }
        public PacketWorldSelectPalette(NetIncomingMessage im) { Deserialize(im); }
    }
}
