using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.FireStormMode)]
    public class PacketFireStormMode : Packet
    {
        public byte Mode;

        public PacketFireStormMode() { }
        public PacketFireStormMode(NetIncomingMessage im) { Deserialize(im); }
    }
}
