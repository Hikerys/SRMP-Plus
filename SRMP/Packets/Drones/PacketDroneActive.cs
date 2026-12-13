using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.DroneActive)]
    public class PacketDroneActive : Packet
    {
        public string ID;
        public bool Enabled;

        public PacketDroneActive() { }
        public PacketDroneActive(NetIncomingMessage im) { Deserialize(im); }
    }
}
