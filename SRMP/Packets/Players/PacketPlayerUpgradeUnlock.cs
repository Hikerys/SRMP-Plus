using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PlayerUpgradeUnlock)]
    public class PacketPlayerUpgradeUnlock : Packet
    {
        public byte Upgrade;

        public PacketPlayerUpgradeUnlock() { }
        public PacketPlayerUpgradeUnlock(NetIncomingMessage im) { Deserialize(im); }
    }
}
