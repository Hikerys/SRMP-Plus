using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.DroneLiquid)]
    public class PacketDroneLiquid : Packet
    {
        public string ID;

        public PacketDroneLiquid() { }
        public PacketDroneLiquid(NetIncomingMessage im) { Deserialize(im); }
    }
}
