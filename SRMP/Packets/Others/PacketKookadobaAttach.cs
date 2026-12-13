using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.KookadobaAttach)]
    public class PacketKookadobaAttach : Packet
    {
        public int ID;
        public int ActorID;

        public PacketKookadobaAttach() { }
        public PacketKookadobaAttach(NetIncomingMessage im) { Deserialize(im); }
    }
}
