using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;

namespace SRMultiplayer.PlusNet
{
    // Queries contain only a random nonce. A matching room signs the nonce and
    // its actual TCP port, so the short invitation is never broadcast.
    internal sealed class LanDiscovery : IDisposable
    {
        private const int DiscoveryPort = 16501;
        private static readonly byte[] Prefix = Encoding.ASCII.GetBytes("SRMP+3?");
        private readonly Socket udp;
        private readonly string key;
        private readonly int port;
        private readonly byte[] query;
        private readonly byte[] buffer = new byte[512];
        private readonly Stopwatch timer = Stopwatch.StartNew();
        private readonly HashSet<IPAddress> targets = new HashSet<IPAddress>();
        private double nextProbe;

        internal LanDiscovery(string key, int hostPort = 0)
        {
            this.key = key;
            port = hostPort;
            udp = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            try
            {
                udp.Blocking = false;
                udp.Bind(new IPEndPoint(IPAddress.Any, port == 0 ? 0 : DiscoveryPort));
                if (port == 0)
                {
                    udp.EnableBroadcast = true;
                    query = Prefix.Concat(RoomLink.RandomBytes(16)).ToArray();
                    targets.Add(IPAddress.Loopback);
                    targets.Add(IPAddress.Broadcast);
                    foreach (var address in LocalAddresses(true)) targets.Add(address);
                }
            }
            catch { udp.Dispose(); throw; }
        }

        internal static IEnumerable<IPAddress> LocalAddresses(bool broadcast)
        {
            var result = new HashSet<IPAddress>();
            try
            {
                foreach (var network in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (network.OperationalStatus != OperationalStatus.Up ||
                        network.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var info in network.GetIPProperties().UnicastAddresses)
                    {
                        if (info.Address.AddressFamily != AddressFamily.InterNetwork ||
                            IPAddress.IsLoopback(info.Address)) continue;
                        if (!broadcast) result.Add(info.Address);
                        else if (info.IPv4Mask != null)
                        {
                            var address = info.Address.GetAddressBytes();
                            var mask = info.IPv4Mask.GetAddressBytes();
                            if (mask[3] >= 254) continue;
                            for (int i = 0; i < 4; ++i) address[i] |= (byte)~mask[i];
                            result.Add(new IPAddress(address));
                        }
                    }
                }
            }
            catch (Exception) { /* Some Unity Mono builds lack adapter enumeration. */ }
            if (!broadcast && result.Count == 0)
            {
                try
                {
                    foreach (var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                        if (ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                            result.Add(ip);
                }
                catch (SocketException) { }
            }
            return result;
        }

        private byte[] Reply(byte[] request, int tcpPort)
        {
            var number = new[] { (byte)tcpPort, (byte)(tcpPort >> 8) };
            var signature = RoomLink.Sign(key, "discovery", request.Concat(number).ToArray());
            return number.Concat(signature).ToArray();
        }

        internal IPEndPoint Poll()
        {
            if (port == 0 && timer.Elapsed.TotalSeconds >= nextProbe)
            {
                nextProbe = timer.Elapsed.TotalSeconds + 0.65;
                foreach (var target in targets)
                    try { udp.SendTo(query, new IPEndPoint(target, DiscoveryPort)); }
                    catch (SocketException) { /* e.g. broadcast disabled on a VPN */ }
            }
            for (int i = 0; i < 16 && udp.Poll(0, SelectMode.SelectRead); i++)
            {
                EndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                try
                {
                    int size = udp.ReceiveFrom(buffer, ref sender);
                    if (port != 0)
                    {
                        if (size == Prefix.Length + 16 && buffer.Take(Prefix.Length).SequenceEqual(Prefix))
                            udp.SendTo(Reply(buffer.Take(size).ToArray(), port), sender);
                    }
                    else if (size == 34)
                    {
                        int tcpPort = buffer[0] | buffer[1] << 8;
                        if (tcpPort > 0 && RoomLink.Matches(Reply(query, tcpPort), buffer.Take(size).ToArray()))
                            return new IPEndPoint(((IPEndPoint)sender).Address, tcpPort);
                    }
                }
                catch (SocketException) { break; }
            }
            return null;
        }

        public void Dispose() => udp.Dispose();
    }
}
