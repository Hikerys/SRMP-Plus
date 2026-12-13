using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.RaceTrigger)]
    public class PacketRaceTrigger : Packet
    {
        public int ID;

        public PacketRaceTrigger() { }
        public PacketRaceTrigger(NetIncomingMessage im) { Deserialize(im); }
    }
}
