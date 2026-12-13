using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.DroneAmmoClear)]
    public class PacketDroneAmmoClear : Packet
    {
        public string ID;

        public PacketDroneAmmoClear() { }
        public PacketDroneAmmoClear(NetIncomingMessage im) { Deserialize(im); }
    }
}
