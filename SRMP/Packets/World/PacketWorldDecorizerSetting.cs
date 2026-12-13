using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldDecorizerSetting)]
    public class PacketWorldDecorizerSetting : Packet
    {
        public string ID;
        public ushort Selected;

        public PacketWorldDecorizerSetting() { }
        public PacketWorldDecorizerSetting(NetIncomingMessage im) { Deserialize(im); }
    }
}
