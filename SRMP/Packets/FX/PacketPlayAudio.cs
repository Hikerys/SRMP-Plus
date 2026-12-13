using Lidgren.Network;
using UnityEngine;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.PlayAudio)]
    public class PacketPlayAudio : Packet
    {
        public string CueName;
        public Vector3 Position;
        public bool Loop;

        public PacketPlayAudio() { }
        public PacketPlayAudio(NetIncomingMessage im) { Deserialize(im); }
    }
}
