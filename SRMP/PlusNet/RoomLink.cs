using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace SRMultiplayer.PlusNet
{
    // Prove knowledge of the room key in both directions before exchanging
    // nicknames, profile identifiers, mod lists or game data.
    internal sealed class RoomLink : IDisposable
    {
        internal const int MaxFrame = 4 * 1024 * 1024;
        internal const int MaxGuests = 15;
        private sealed class Pending
        {
            public double Deadline;
            public byte[] Challenge;
            public byte[] Expected;
        }

        private readonly ITransport transport;
        private readonly bool host;
        private readonly string key;
        private readonly Dictionary<int, Pending> pending = new Dictionary<int, Pending>();
        private readonly HashSet<int> active = new HashSet<int>();
        private readonly HashSet<int> failed = new HashSet<int>();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private bool disposed;

        internal event Action<int> Connected;
        internal event Action<int, byte[]> Received;
        internal event Action<int, string> Disconnected;

        internal RoomLink(ITransport transport, bool host, string key)
        {
            this.transport = transport;
            this.host = host;
            this.key = key;
            transport.Connected += Start;
            transport.Received += Receive;
            transport.Disconnected += Lost;
        }

        internal static byte[] RandomBytes(int count)
        {
            var bytes = new byte[count];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return bytes;
        }

        internal static string GenerateCode()
        {
            const string symbols = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            return new string(RandomBytes(7).Select(b => symbols[b & 31]).ToArray());
        }

        internal static byte[] Sign(string code, string label, byte[] input)
        {
            using (var mac = new HMACSHA256(Encoding.ASCII.GetBytes("SRMP+3/" + label + "/" + code)))
                return mac.ComputeHash(input);
        }

        internal static bool Matches(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length) return false;
            int diff = 0;
            for (int i = 0; i < left.Length; i++) diff |= left[i] ^ right[i];
            return diff == 0;
        }

        private void Start(int id)
        {
            if (disposed || active.Contains(id) || pending.ContainsKey(id)) return;
            if (active.Count + pending.Count >= (host ? MaxGuests : 1))
            {
                transport.Close(id);
                return;
            }
            var state = new Pending { Deadline = clock.Elapsed.TotalSeconds + 15 };
            pending.Add(id, state);
            if (host)
            {
                state.Challenge = RandomBytes(16);
                if (!transport.Send(id, state.Challenge, true)) failed.Add(id);
            }
        }

        private void Receive(int id, byte[] bytes)
        {
            if (disposed || failed.Contains(id)) return;
            if (active.Contains(id))
            {
                Received?.Invoke(id, bytes);
                return;
            }
            if (!pending.TryGetValue(id, out var state)) return;
            if (!host && state.Expected == null && bytes.Length == 16)
            {
                var nonce = RandomBytes(16);
                var input = bytes.Concat(nonce).ToArray();
                state.Expected = Sign(key, "host", input);
                if (!transport.Send(id, nonce.Concat(Sign(key, "guest", input)).ToArray(), true))
                    failed.Add(id);
                return;
            }
            if (host && bytes.Length == 48)
            {
                var input = state.Challenge.Concat(bytes.Take(16)).ToArray();
                if (Matches(Sign(key, "guest", input), bytes.Skip(16).ToArray()) &&
                    transport.Send(id, Sign(key, "host", input), true))
                {
                    Accept(id);
                    return;
                }
            }
            if (!host && Matches(state.Expected, bytes))
            {
                Accept(id);
                return;
            }
            Drop(id, "Проверьте код приглашения и версию SRMP+.");
        }

        private void Accept(int id)
        {
            pending.Remove(id);
            active.Add(id);
            Connected?.Invoke(id);
        }

        internal void Poll()
        {
            if (disposed) return;
            transport.Poll();
            if (disposed) return;
            foreach (var id in failed.ToArray()) Drop(id, "Не удалось отправить данные.");
            var now = clock.Elapsed.TotalSeconds;
            if (pending.Count != 0)
                foreach (var entry in pending.ToArray())
                    if (entry.Value.Deadline <= now) Drop(entry.Key, "Истекло время проверки кода.");
        }

        internal bool Send(int id, byte[] bytes, bool reliable = true)
        {
            if (disposed || !active.Contains(id) || failed.Contains(id)) return false;
            if (bytes.Length <= MaxFrame && transport.Send(id, bytes, reliable)) return true;
            if (reliable) failed.Add(id);
            return false;
        }

        private void Lost(int id, string reason)
        {
            if (disposed) return;
            failed.Remove(id);
            if (pending.Remove(id) && !host)
                reason = "Хост отклонил подключение. Проверьте код и свободные места.";
            bool wasActive = active.Remove(id);
            if (!host || wasActive || id == 0) Disconnected?.Invoke(id, reason);
        }

        internal void Close(int id)
        {
            active.Remove(id);
            pending.Remove(id);
            failed.Remove(id);
            transport.Close(id);
        }

        private void Drop(int id, string reason)
        {
            if (disposed) return;
            transport.Close(id);
            Lost(id, reason);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            transport.Connected -= Start;
            transport.Received -= Receive;
            transport.Disconnected -= Lost;
            transport.Dispose();
            pending.Clear();
            active.Clear();
            failed.Clear();
        }
    }
}
