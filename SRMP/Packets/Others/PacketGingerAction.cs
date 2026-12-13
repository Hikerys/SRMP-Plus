using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GingerAction)]
    public class PacketGingerAction : Packet
    {
        public string ID;
        public bool Grow;
        public bool Harvest;

        public PacketGingerAction() { }
        public PacketGingerAction(NetIncomingMessage im) { Deserialize(im); }
    }
}
