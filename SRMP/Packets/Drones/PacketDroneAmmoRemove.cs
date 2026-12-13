using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.DroneAmmoRemove)]
    public class PacketDroneAmmoRemove : Packet
    {
        public string ID;

        public PacketDroneAmmoRemove() { }
        public PacketDroneAmmoRemove(NetIncomingMessage im) { Deserialize(im); }
    }
}
