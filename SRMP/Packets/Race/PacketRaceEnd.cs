using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.RaceEnd)]
    public class PacketRaceEnd : Packet
    {
        public string ID;

        public PacketRaceEnd() { }
        public PacketRaceEnd(NetIncomingMessage im) { Deserialize(im); }
    }
}
