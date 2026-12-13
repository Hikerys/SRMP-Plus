using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.DroneAmmoAdd)]
    public class PacketDroneAmmoAdd : Packet
    {
        public string ID;
        public ushort Ident;

        public PacketDroneAmmoAdd() { }
        public PacketDroneAmmoAdd(NetIncomingMessage im) { Deserialize(im); }
    }
}
