using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using Steamworks;
using State = Steamworks.ESteamNetworkingConnectionState;
using Sockets = Steamworks.SteamNetworkingSockets;

namespace SRMultiplayer.PlusNet
{
    // The game owns Steam initialization and pumps callbacks in SteamManager.Update.
    // Only the optional Steam mode subscribes. There is no public lobby or listing.
    internal sealed class SteamTransport : ITransport
    {
        private const int VirtualPort = 16503;
        internal const int Chunk = 128 * 1024;
        internal const int Header = 8; // total frame bytes, byte offset (little endian)
        private const string Offline = "Запустите игру из Steam в сетевом режиме или выберите локальную сеть.";
        private const string BadCode = "Неверный код Steam. Скопируйте приглашение целиком.";
        private const string Lost = "Соединение через Steam закрыто.";

        private sealed class Peer
        {
            internal int Id;
            internal HSteamNetConnection Handle;
            internal CSteamID Owner;
            internal bool Ready;
            internal double Deadline;
            internal readonly FrameReader Reader = new FrameReader();
            internal string Error;
        }

        private readonly Dictionary<int, Peer> peers = new Dictionary<int, Peer>();
        private readonly Queue<SteamNetConnectionStatusChangedCallback_t> changes =
            new Queue<SteamNetConnectionStatusChangedCallback_t>();
        private readonly Stopwatch timer = Stopwatch.StartNew();
        private readonly IntPtr[] messages = new IntPtr[32];
        private readonly byte[] scratch = new byte[Chunk + Header];
        private Callback<SteamNetConnectionStatusChangedCallback_t> callback;
        private HSteamListenSocket listener;
        private int lastId;
        private bool disposed;

        public event Action<int> Connected;
        public event Action<int, byte[]> Received;
        public event Action<int, string> Disconnected;

        internal static bool Available
        {
            get
            {
                // SteamManager.Initialized creates a manager when absent. Never do
                // that in a non-Steam session or after the game shut Steam down.
                try { return (int)SteamAPI.GetHSteamUser() != 0 && SteamUser.BLoggedOn(); }
                catch (Exception) { return false; }
            }
        }

        private void Begin()
        {
            if (disposed || callback != null) throw new InvalidOperationException("Сеанс уже запущен или закрыт.");
            if (!Available) throw new InvalidOperationException(Offline);
            callback = Callback<SteamNetConnectionStatusChangedCallback_t>.Create(changes.Enqueue);
        }

        internal string Host(string secret)
        {
            Begin();
            try
            {
                var code = FormatCode((uint)SteamUser.GetSteamID().GetAccountID(), secret);
                listener = Sockets.CreateListenSocketP2P(VirtualPort, 0, null);
                if (listener == HSteamListenSocket.Invalid)
                    throw new InvalidOperationException("Steam не смог открыть комнату. Проверьте подключение к Steam.");
                return code;
            }
            catch { Dispose(); throw; }
        }

        internal static string FormatCode(uint account, string secret) => $"S-{account:X8}-{secret}";

        internal static uint ParseCode(string code, out string secret)
        {
            var fields = (code ?? "").Trim().ToUpperInvariant().Split('-');
            if (fields.Length != 3 || fields[0] != "S" || fields[1].Length != 8 ||
                !uint.TryParse(fields[1], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint account) ||
                account == 0 || fields[2].Length != 7 ||
                fields[2].Any(c => !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9')))
                throw new FormatException(BadCode);
            secret = fields[2];
            return account;
        }

        internal string Join(string code)
        {
            var account = ParseCode(code, out var secret);
            Begin();
            try
            {
                var host = new CSteamID(new AccountID_t(account), EUniverse.k_EUniversePublic, EAccountType.k_EAccountTypeIndividual);
                if (host == SteamUser.GetSteamID()) throw new InvalidOperationException("Это ваш собственный код Steam.");
                if (!IsFriend(host)) throw new InvalidOperationException("Проверьте код и добавьте хоста в друзья Steam.");
                var identity = new SteamNetworkingIdentity();
                identity.SetSteamID(host);
                var handle = Sockets.ConnectP2P(ref identity, VirtualPort, 0, null);
                if (handle == HSteamNetConnection.Invalid)
                    throw new InvalidOperationException("Steam не смог начать подключение. Проверьте код и статус хоста.");
                Track(handle, host);
                return secret;
            }
            catch { Dispose(); throw; }
        }

        private static bool IsFriend(CSteamID steamId) => steamId.IsValid() && steamId.BIndividualAccount() &&
            SteamFriends.GetFriendRelationship(steamId) == EFriendRelationship.k_EFriendRelationshipFriend;

        private void Track(HSteamNetConnection handle, CSteamID owner)
        {
            var peer = new Peer { Id = ++lastId, Owner = owner, Handle = handle, Deadline = timer.Elapsed.TotalSeconds + 25 };
            peers.Add(peer.Id, peer);
        }

        private void Process(SteamNetConnectionStatusChangedCallback_t change)
        {
            var handle = change.m_hConn;
            var info = change.m_info;
            var peer = peers.Values.FirstOrDefault(p => p.Handle == handle);
            if (peer == null)
            {
                // Ignore outgoing connections and events belonging to other sockets.
                if (listener == HSteamListenSocket.Invalid || info.m_hListenSocket != listener ||
                    info.m_eState != State.k_ESteamNetworkingConnectionState_Connecting) return;
                var remote = info.m_identityRemote.GetSteamID();
                if (peers.Count >= RoomLink.MaxGuests || !IsFriend(remote) || peers.Values.Any(p => p.Owner == remote) ||
                    Sockets.AcceptConnection(handle) != EResult.k_EResultOK)
                {
                    Sockets.CloseConnection(handle, 0, "Room unavailable", false);
                    return;
                }
                Track(handle, remote);
                return;
            }

            switch (info.m_eState)
            {
                case State.k_ESteamNetworkingConnectionState_Connected:
                    if (peer.Ready || peer.Error != null) return;
                    if (peer.Owner != info.m_identityRemote.GetSteamID())
                    {
                        peer.Error = "Steam не подтвердил личность игрока.";
                        return;
                    }
                    // Steam's default send queue is smaller than one large world
                    // snapshot. Increase this connection's limit only.
                    ConfigureQueue(handle);
                    peer.Ready = true;
                    Connected?.Invoke(peer.Id);
                    break;
                case State.k_ESteamNetworkingConnectionState_ClosedByPeer:
                case State.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
                    // Poll remaining messages before freeing the handle, e.g. a
                    // final kick reason or a host's shutdown announcement.
                    peer.Error = peer.Ready ? Lost : "Не удалось подключиться через Steam. Проверьте код и доступность комнаты.";
                    break;
            }
        }

        private static unsafe void ConfigureQueue(HSteamNetConnection handle)
        {
            int size = 3 * RoomLink.MaxFrame;
            SteamNetworkingUtils.SetConfigValue(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendBufferSize,
                ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Connection, new IntPtr((long)(uint)handle),
                ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32, (IntPtr)(&size));
        }

        public void Poll()
        {
            if (disposed) return;
            while (changes.Count > 0) Process(changes.Dequeue());
            foreach (var peer in peers.Values.ToArray())
            {
                if (!peers.ContainsKey(peer.Id)) continue;
                if (peer.Ready) Receive(peer);
                else if (timer.Elapsed.TotalSeconds >= peer.Deadline)
                    peer.Error = "Хост не отвечает через Steam. Проверьте код и повторите попытку.";
                if (peer.Error != null && peers.ContainsKey(peer.Id))
                {
                    Close(peer.Id);
                    Disconnected?.Invoke(peer.Id, peer.Error);
                }
            }
        }

        public unsafe bool Send(int id, byte[] data, bool reliable)
        {
            if (!peers.TryGetValue(id, out var peer) || !peer.Ready || peer.Error != null ||
                data.Length == 0 || data.Length > RoomLink.MaxFrame) return false;

            // Reliable messages preserve boundaries and order. Only small,
            // single-message updates can use the unordered datagram path.
            reliable |= data.Length > 1024;
            int flags = reliable ? Constants.k_nSteamNetworkingSend_Reliable : Constants.k_nSteamNetworkingSend_Unreliable;
            fixed (byte* address = scratch)
            {
                for (int offset = 0; offset < data.Length; offset += Chunk)
                {
                    int length = WriteChunk(data, offset, scratch);
                    var result = Sockets.SendMessageToConnection(peer.Handle, (IntPtr)address, (uint)length, flags, out _);
                    if (result == EResult.k_EResultOK) continue;
                    if (reliable) peer.Error = "Не удалось отправить данные через Steam.";
                    return false;
                }
            }
            return true;
        }

        // The game's older Steamworks.NET instance Release() passes m_pfnRelease
        // instead of the native message pointer. Pass the original handle directly.
        [DllImport("steam_api64", EntryPoint = "SteamAPI_SteamNetworkingMessage_t_Release", CallingConvention = CallingConvention.Cdecl)]
        private static extern void ReleaseMessage(IntPtr message);

        private void Receive(Peer peer)
        {
            int budget = RoomLink.MaxFrame + 64 * 1024;
            for (int batch = 0; batch < 16 && budget > 0; batch++)
            {
                int count = Sockets.ReceiveMessagesOnConnection(peer.Handle, messages, messages.Length);
                if (count < 0) { peer.Error = Lost; return; }
                try
                {
                    for (int i = 0; i < count; ++i)
                    {
                        // Only the first two fields of SteamNetworkingMessage_t
                        // are needed. Do not copy its nested identity or delegates.
                        var payload = Marshal.ReadIntPtr(messages[i]);
                        int size = Marshal.ReadInt32(messages[i], IntPtr.Size);
                        if (!peer.Reader.Append(payload, size, out var frame))
                        {
                            peer.Error = "Получен неверный пакет Steam.";
                            return;
                        }
                        budget -= size;
                        if (frame == null) continue;
                        Received?.Invoke(peer.Id, frame);
                        if (!peers.ContainsKey(peer.Id)) return;
                    }
                }
                finally
                {
                    for (int i = 0; i < count; ++i) ReleaseMessage(messages[i]);
                }
                if (count < messages.Length) return;
            }
        }

        internal static int WriteChunk(byte[] frame, int offset, byte[] destination)
        {
            int length = Math.Min(Chunk, frame.Length - offset);
            for (int i = 0; i < 4; ++i)
            {
                destination[i] = (byte)(frame.Length >> (8 * i));
                destination[4 + i] = (byte)(offset >> (8 * i));
            }
            Buffer.BlockCopy(frame, offset, destination, Header, length);
            return length + Header;
        }

        internal sealed class FrameReader
        {
            private int nextOffset;
            private byte[] buffer;

            internal bool Append(IntPtr payload, int size, out byte[] frame)
            {
                frame = null;
                if (payload == IntPtr.Zero || size <= Header || size > Chunk + Header) return false;
                int total = Marshal.ReadInt32(payload);
                int offset = Marshal.ReadInt32(payload, 4);
                int count = size - Header;
                if (total <= 0 || total > RoomLink.MaxFrame || offset < 0 || offset >= total ||
                    count != Math.Min(Chunk, total - offset)) return false;
                if (count == total)
                {
                    // An unreliable message may arrive between reliable fragments.
                    frame = new byte[count];
                    Marshal.Copy(IntPtr.Add(payload, Header), frame, 0, count);
                    return true;
                }
                if (offset != nextOffset) return false;
                if (offset == 0) buffer = new byte[total];
                if (buffer.Length != total) return false;
                Marshal.Copy(IntPtr.Add(payload, Header), buffer, offset, count);
                nextOffset += count;
                if (nextOffset == total)
                {
                    frame = buffer;
                    buffer = null;
                    nextOffset = 0;
                }
                return true;
            }
        }

        public void Close(int id)
        {
            if (!peers.TryGetValue(id, out var peer)) return;
            peers.Remove(id);
            if (peer.Ready) Sockets.FlushMessagesOnConnection(peer.Handle);
            Sockets.CloseConnection(peer.Handle, 0, "SRMP+ session closed", true);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            callback?.Dispose();
            changes.Clear();
            foreach (int id in peers.Keys.ToArray()) Close(id);
            if (listener != HSteamListenSocket.Invalid) Sockets.CloseListenSocket(listener);
        }
    }
}
