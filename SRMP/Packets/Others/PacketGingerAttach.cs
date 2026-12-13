using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GingerAttach)]
    public class PacketGingerAttach : Packet
    {
        public string ID;
        public int ActorID;

        public PacketGingerAttach() { }
        public PacketGingerAttach(NetIncomingMessage im) { Deserialize(im); }
    }
}
