using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GadgetRotation)]
    public class PacketGadgetRotation : Packet
    {
        public string ID;
        public float Rotation;

        public PacketGadgetRotation() { }
        public PacketGadgetRotation(NetIncomingMessage im) { Deserialize(im); }
    }
}
