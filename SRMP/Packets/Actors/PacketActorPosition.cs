using Lidgren.Network;
using UnityEngine;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.ActorPosition)]
    public class PacketActorPosition : Packet
    {
        public int ID;
        public Vector3 Position;
        public Quaternion Rotation;

        public PacketActorPosition() { }
        public PacketActorPosition(NetIncomingMessage im) { Deserialize(im); }
    }
}
