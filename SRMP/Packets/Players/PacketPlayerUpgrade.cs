using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PlayerUpgrade)]
    public class PacketPlayerUpgrade : Packet
    {
        public byte Upgrade;

        public PacketPlayerUpgrade() { }
        public PacketPlayerUpgrade(NetIncomingMessage im) { Deserialize(im); }
    }
}
