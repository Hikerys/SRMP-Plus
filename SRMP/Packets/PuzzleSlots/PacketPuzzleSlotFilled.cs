using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PuzzleSlotFilled)]
    public class PacketPuzzleSlotFilled : Packet
    {
        public string ID;

        public PacketPuzzleSlotFilled() { }
        public PacketPuzzleSlotFilled(NetIncomingMessage im) { Deserialize(im); }
    }
}
