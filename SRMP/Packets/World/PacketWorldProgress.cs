using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldProgress)]
    public class PacketWorldProgress : Packet
    {
        public ushort Type;
        public int Amount;

        public PacketWorldProgress() { }
        public PacketWorldProgress(NetIncomingMessage im) { Deserialize(im); }
    }
}
