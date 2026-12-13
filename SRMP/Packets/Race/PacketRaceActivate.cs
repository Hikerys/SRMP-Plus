using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.RaceActivate)]
    public class PacketRaceActivate : Packet
    {
        public string ID;

        public PacketRaceActivate() { }
        public PacketRaceActivate(NetIncomingMessage im) { Deserialize(im); }
    }
}
