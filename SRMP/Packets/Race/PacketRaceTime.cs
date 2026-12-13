using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.RaceTime)]
    public class PacketRaceTime : Packet
    {
        public string ID;
        public float Time;

        public PacketRaceTime() { }
        public PacketRaceTime(NetIncomingMessage im) { Deserialize(im); }
    }
}
