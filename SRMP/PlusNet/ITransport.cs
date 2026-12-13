using System;

namespace SRMultiplayer.PlusNet
{
    // One instance per room. All callbacks run on the game thread inside Poll.
    // Peer numbers are unique for the lifetime of the transport, zero means a room error.
    internal interface ITransport : IDisposable
    {
        event Action<int> Connected;
        event Action<int, byte[]> Received;
        event Action<int, string> Disconnected;
        void Poll();
        bool Send(int peer, byte[] data, bool reliable);
        void Close(int peer);
    }
}
