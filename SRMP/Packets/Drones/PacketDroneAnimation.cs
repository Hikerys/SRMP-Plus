using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.DroneAnimation)]
    public class PacketDroneAnimation : Packet
    {
        public string ID;
        public byte Anim;

        public PacketDroneAnimation() { }
        public PacketDroneAnimation(NetIncomingMessage im) { Deserialize(im); }
    }
}
