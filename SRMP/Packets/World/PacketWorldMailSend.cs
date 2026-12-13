using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldMailSend)]
    public class PacketWorldMailSend : Packet
    {
        public byte Type;
        public string Key;

        public PacketWorldMailSend() { }
        public PacketWorldMailSend(NetIncomingMessage im) { Deserialize(im); }
    }
}
