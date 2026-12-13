using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.DroneStationEnabled)]
    public class PacketDroneStationEnabled : Packet
    {
        public string ID;
        public bool Enabled;

        public PacketDroneStationEnabled() { }
        public PacketDroneStationEnabled(NetIncomingMessage im) { Deserialize(im); }
    }
}
