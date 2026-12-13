using Lidgren.Network;

namespace SRMultiplayer.Packets
{
    public interface IPacket
    {
        PacketType GetPacketType();

        /// <summary>Writes the packet type and payload to the outgoing message.</summary>
        void Serialize(NetOutgoingMessage om);

        /// <summary>Reads the payload after the dispatcher has consumed the packet type.</summary>
        void Deserialize(NetIncomingMessage im);
    }
}
