using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.KookadobaAction)]
    public class PacketKookadobaAction : Packet
    {
        public int ID;
        public bool Grow;
        public bool Harvest;

        public PacketKookadobaAction() { }
        public PacketKookadobaAction(NetIncomingMessage im) { Deserialize(im); }
    }
}
