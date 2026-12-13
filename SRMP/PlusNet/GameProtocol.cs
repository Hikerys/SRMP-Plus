using Lidgren.Network;
using SRMultiplayer.Packets;
using System;
using System.IO;

namespace SRMultiplayer.Enums
{
    public enum NetworkClientStatus { None, Connecting, Authenticating, Connected, Disconnected }
}

namespace SRMultiplayer.Networking
{
    public enum NetworkPlayerState { None, Authenticating, Connected, Disconnected }

    internal static class GameProtocol
    {
        internal static byte[] Serialize(IPacket packet)
        {
            var message = new NetOutgoingMessage();
            packet.Serialize(message);
            return Finish(message);
        }

        // Lidgren's buffer capacity can exceed the number of bytes actually written.
        internal static byte[] Finish(NetOutgoingMessage message)
        {
            var bytes = message.Data;
            if (bytes.Length != message.LengthBytes) Array.Resize(ref bytes, message.LengthBytes);
            return bytes;
        }

        internal static NetIncomingMessage Read(byte[] data, out PacketType type)
        {
            if (data.Length < 2) throw new InvalidDataException("Missing packet type.");
            var message = new NetIncomingMessage { Data = data, LengthBytes = data.Length };
            type = (PacketType)message.ReadUInt16();
            return message;
        }

        // Only transient position/animation data may be dropped or reordered.
        // Chat, inventory, scene changes and snapshots always traverse the reliable stream.
        internal static bool Reliable(IPacket packet, NetDeliveryMethod delivery)
        {
            if (delivery != NetDeliveryMethod.Unreliable && delivery != NetDeliveryMethod.UnreliableSequenced)
                return true;
            switch (packet.GetPacketType())
            {
                case PacketType.ActorPosition:
                case PacketType.PlayerAnimation:
                case PacketType.DronePosition:
                    return false;
                case PacketType.PlayerPosition:
                    // OnLoad is false for console teleports. Restored positions
                    // explicitly request ordered delivery in SendPosition.
                    return !((PacketPlayerPosition)packet).OnLoad;
                default:
                    return true;
            }
        }
    }
}
