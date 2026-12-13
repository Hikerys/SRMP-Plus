using System;

namespace SRMultiplayer.Packets
{
    public class PacketAttribute : Attribute
    {
        public PacketType Type;

        public PacketAttribute(PacketType type)
        {
            Type = type;
        }
    }
}
