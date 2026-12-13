using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldMailRead)]
    public class PacketWorldMailRead : Packet
    {
        public byte Type;
        public string Key;

        public PacketWorldMailRead() { }
        public PacketWorldMailRead(NetIncomingMessage im) { Deserialize(im); }
    }
}
