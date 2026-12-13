using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PuzzleGateActivate)]
    public class PacketPuzzleGateActivate : Packet
    {
        public PacketPuzzleGateActivate() { }
        public PacketPuzzleGateActivate(NetIncomingMessage im) { Deserialize(im); }
    }
}
