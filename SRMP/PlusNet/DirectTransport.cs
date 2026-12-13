using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace SRMultiplayer.PlusNet
{
    // One TCP stream per guest. Framing is little-endian uint32 length + payload.
    // Zero length is a heartbeat. All I/O apart from asynchronous connect is
    // nonblocking and has a per-tick budget so a slow peer cannot stall Unity.
    internal sealed class DirectTransport : ITransport
    {
        private sealed class Peer
        {
            internal Socket Socket;
            internal int Id;
            internal double LastRead, LastWrite;
            internal readonly Queue<byte[]> Outgoing = new Queue<byte[]>();
            internal int Offset, Queued;
            internal readonly byte[] Header = new byte[4];
            internal byte[] Payload;
            internal int Filled;
        }

        public event Action<int> Connected;
        public event Action<int, byte[]> Received;
        public event Action<int, string> Disconnected;
        private readonly Dictionary<int, Peer> peers = new Dictionary<int, Peer>();
        private readonly byte[] input = new byte[65536];
        private readonly Stopwatch timer = Stopwatch.StartNew();
        private int lastId;
        private Socket listener, connecting;
        private IAsyncResult connect;
        private LanDiscovery discovery;
        private bool disposed;

        internal bool DiscoveryAvailable => discovery != null;
        internal string[] DirectInvites { get; private set; } = Array.Empty<string>();

        private static Socket Tcp() => new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        internal void Host(string key, int port)
        {
            if (port < 1 || port > 65535) throw new ArgumentException("Укажите порт от 1 до 65535.");
            listener = Tcp();
            listener.Blocking = false;
            listener.Bind(new IPEndPoint(IPAddress.Any, port));
            listener.Listen(16);
            try { discovery = new LanDiscovery(key, port); }
            catch (SocketException) { /* Full invitations still work if discovery is busy. */ }
            DirectInvites = LanDiscovery.LocalAddresses(false)
                .Select(ip => $"{ip}:{port}#{key}").ToArray();
        }

        internal string Join(string code)
        {
            var parts = code.Split('#');
            string key = parts.Last();
            if (parts.Length > 2 || key.Length != 7 || key.Any(c => !(c >= 'A' && c <= 'Z' || c >= '0' && c <= '9')))
                throw new FormatException("Введите 7 символов кода или приглашение вида IP:порт#код.");
            if (parts.Length == 1) discovery = new LanDiscovery(key);
            else
            {
                var address = parts[0].Split(':');
                if (address.Length != 2 || address[0].Count(c => c == '.') != 3 ||
                    !IPAddress.TryParse(address[0], out var ip) || ip.AddressFamily != AddressFamily.InterNetwork ||
                    !int.TryParse(address[1], out var port) || port < 1 || port > 65535)
                    throw new FormatException("Проверьте IPv4-адрес и порт в приглашении.");
                Connect(new IPEndPoint(ip, port));
            }
            return key;
        }

        private void Connect(IPEndPoint endpoint)
        {
            connecting = Tcp();
            connect = connecting.BeginConnect(endpoint, null, null);
        }

        private void Add(Socket socket)
        {
            try
            {
                socket.NoDelay = true;
                socket.Blocking = false;
                var now = timer.Elapsed.TotalSeconds;
                var peer = new Peer { Id = ++lastId, Socket = socket, LastRead = now, LastWrite = now };
                peers.Add(peer.Id, peer);
            }
            catch { socket.Dispose(); throw; }
            Connected?.Invoke(lastId);
        }

        public void Poll()
        {
            if (disposed) return;
            if (discovery != null)
            {
                var endpoint = discovery.Poll();
                if (endpoint != null)
                {
                    discovery.Dispose();
                    discovery = null;
                    Connect(endpoint);
                }
                else if (listener == null && timer.Elapsed.TotalSeconds > 7)
                {
                    discovery.Dispose();
                    discovery = null;
                    Disconnected?.Invoke(0, "Комната в локальной сети не найдена. Проверьте код или вставьте полное приглашение.");
                    return;
                }
            }
            if (listener != null)
            {
                for (int i = 0; i < 4 && !disposed && listener.Poll(0, SelectMode.SelectRead); i++)
                {
                    Socket socket;
                    try { socket = listener.Accept(); }
                    catch (SocketException) { break; }
                    Add(socket);
                }
            }
            else if (connect != null && connect.IsCompleted)
            {
                var socket = connecting;
                connecting = null;
                try { socket.EndConnect(connect); }
                catch (SocketException)
                {
                    socket.Dispose();
                    Disconnected?.Invoke(0, "Нет связи с хостом. Проверьте адрес, порт и настройки сети.");
                    return;
                }
                finally { connect = null; }
                Add(socket);
            }

            foreach (var peer in peers.Values.ToArray())
            {
                if (disposed || !peers.ContainsKey(peer.Id)) continue;
                try
                {
                    Read(peer);
                    if (disposed || !peers.ContainsKey(peer.Id)) continue;
                    double now = timer.Elapsed.TotalSeconds;
                    if (now - peer.LastRead > 60) throw new IOException("Истекло время ожидания ответа.");
                    if (now - peer.LastWrite > 5 && peer.Queued == 0) Queue(peer, Array.Empty<byte>());
                    Flush(peer);
                }
                catch (Exception e) when (e is IOException || e is SocketException || e is InvalidDataException)
                {
                    Close(peer.Id);
                    Disconnected?.Invoke(peer.Id, "Соединение прервано.");
                }
            }
        }

        private void Read(Peer peer)
        {
            for (int n = 0; n < 8 && peer.Socket.Poll(0, SelectMode.SelectRead); n++)
            {
                int count = peer.Socket.Receive(input, 0, input.Length, SocketFlags.None, out var error);
                if (error == SocketError.WouldBlock) return;
                if (error != SocketError.Success || count <= 0) throw new EndOfStreamException();
                peer.LastRead = timer.Elapsed.TotalSeconds;
                int index = 0;
                while (index < count)
                {
                    var dest = peer.Payload ?? peer.Header;
                    int size = Math.Min(dest.Length - peer.Filled, count - index);
                    Buffer.BlockCopy(input, index, dest, peer.Filled, size);
                    index += size;
                    peer.Filled += size;
                    if (peer.Filled < dest.Length) continue;
                    peer.Filled = 0;
                    if (peer.Payload == null)
                    {
                        int length = BitConverter.ToInt32(peer.Header, 0);
                        if (length < 0 || length > RoomLink.MaxFrame) throw new InvalidDataException();
                        if (length != 0) peer.Payload = new byte[length];
                    }
                    else
                    {
                        peer.Payload = null;
                        Received?.Invoke(peer.Id, dest);
                        if (disposed || !peers.ContainsKey(peer.Id)) return;
                    }
                }
            }
        }

        public bool Send(int id, byte[] data, bool reliable)
        {
            if (!peers.TryGetValue(id, out var peer) || data.Length == 0 || data.Length > RoomLink.MaxFrame ||
                peer.Queued + data.Length > 3 * RoomLink.MaxFrame) return false;
            Queue(peer, data);
            return true;
        }

        private static void Queue(Peer peer, byte[] data)
        {
            var frame = new byte[data.Length + 4];
            Buffer.BlockCopy(BitConverter.GetBytes(data.Length), 0, frame, 0, 4);
            Buffer.BlockCopy(data, 0, frame, 4, data.Length);
            peer.Outgoing.Enqueue(frame);
            peer.Queued += frame.Length;
        }

        private void Flush(Peer peer)
        {
            int budget = 512 * 1024;
            while (peer.Outgoing.Count != 0 && budget > 0)
            {
                var frame = peer.Outgoing.Peek();
                int count = peer.Socket.Send(frame, peer.Offset, Math.Min(frame.Length - peer.Offset, budget),
                    SocketFlags.None, out var error);
                if (error == SocketError.WouldBlock || error == SocketError.NoBufferSpaceAvailable) return;
                if (error != SocketError.Success || count <= 0) throw new EndOfStreamException();
                peer.LastWrite = timer.Elapsed.TotalSeconds;
                peer.Offset += count;
                peer.Queued -= count;
                budget -= count;
                if (peer.Offset == frame.Length)
                {
                    peer.Outgoing.Dequeue();
                    peer.Offset = 0;
                }
            }
        }

        public void Close(int id)
        {
            if (!peers.TryGetValue(id, out var peer)) return;
            peers.Remove(id);
            try
            {
                Flush(peer);
                peer.Socket.Shutdown(SocketShutdown.Send);
            }
            catch (SocketException) { }
            catch (IOException) { }
            finally { peer.Socket.Dispose(); }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            listener?.Dispose();
            connecting?.Dispose();
            discovery?.Dispose();
            foreach (var id in peers.Keys.ToArray()) Close(id);
        }
    }
}
