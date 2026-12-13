using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.WorldSwitchActivate)]
    public class PacketWorldSwitchActivate : Packet
    {
        public string ID;
        public byte State;

        public PacketWorldSwitchActivate() { }
        public PacketWorldSwitchActivate(NetIncomingMessage im) { Deserialize(im); }
    }
}
