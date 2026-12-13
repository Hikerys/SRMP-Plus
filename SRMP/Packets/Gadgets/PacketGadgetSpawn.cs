using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GadgetSpawn)]
    public class PacketGadgetSpawn : Packet
    {
        public string ID;
        public ushort Ident;
        public float Rotation;

        public PacketGadgetSpawn() { }
        public PacketGadgetSpawn(NetIncomingMessage im) { Deserialize(im); }
    }
}
