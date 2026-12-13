using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PlayerJoined)]
    public class PacketPlayerJoined : Packet
    {
        public byte ID;
        public string Username;

        public PacketPlayerJoined() { }
        public PacketPlayerJoined(NetIncomingMessage im) { Deserialize(im); }
    }
}
