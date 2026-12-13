using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.AccessDoorOpen)]
    public class PacketAccessDoorOpen : Packet
    {
        public string ID;
        public byte State;

        public PacketAccessDoorOpen() { }
        public PacketAccessDoorOpen(NetIncomingMessage im) { Deserialize(im); }
    }
}
