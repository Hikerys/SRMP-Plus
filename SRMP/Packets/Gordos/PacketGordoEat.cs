using Lidgren.Network;
using UnityEngine;

namespace SRMultiplayer.Packets
{
    [Packet(PacketType.GordoEat)]
    public class PacketGordoEat : Packet
    {
        public string ID;
        public Vector3 Position;
        public Quaternion Rotation;
        public int Count;
        public bool Favorite;

        public PacketGordoEat() { }
        public PacketGordoEat(NetIncomingMessage im) { Deserialize(im); }
    }
}
