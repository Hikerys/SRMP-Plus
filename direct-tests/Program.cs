using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using SRMultiplayer.PlusNet;

// Run without Unity or Steam. Requires UDP 16501 and ephemeral TCP ports.
static void Check(bool success, string message)
{
    if (!success) throw new InvalidOperationException(message);
}

static void Pump(string step, Func<bool> done, IEnumerable<Endpoint> rooms, int seconds = 5)
{
    var timer = Stopwatch.StartNew();
    while (!done())
    {
        if (timer.Elapsed.TotalSeconds > seconds) throw new TimeoutException(step);
        foreach (var room in rooms) room.Link.Poll();
        Thread.Sleep(2);
    }
}

static void CheckFormat()
{
    foreach (var input in new[] { "", "AB12", "ABC_123", "12345678", "A#B#ABCDEFG",
        "127.0.0.1:0#ABCDEFG", "127.0.0.1:65536#ABCDEFG", "127.0.0.1#ABCDEFG",
        "256.0.0.1:16500#ABCDEFG", "localhost:16500#ABCDEFG" })
    {
        using var tcp = new DirectTransport();
        try { tcp.Join(input); throw new Exception("Invalid invitation accepted: " + input); }
        catch (FormatException) { }
    }
    foreach (int port in new[] { -1, 0, 65536 })
    {
        using var tcp = new DirectTransport();
        try { tcp.Host("ABCDEFG", port); throw new Exception("Invalid port accepted: " + port); }
        catch (ArgumentException) { }
    }
    Console.WriteLine("OK  Invalid invitation formats and out-of-range ports rejected");
}

static void CheckRoom()
{
    using var host = new Endpoint();
    Check(host.Discovery, "UDP 16501 is in use. Stop other SRMP+ rooms for this test.");
    Check(host.Key.Length == 7 && host.Key.All(char.IsAsciiLetterOrDigit), "Unexpected LAN code");
    using var direct = new Endpoint(host.Invite);
    Pump("IP join", () => direct.Peers.Count == 1 && host.Peers.Count == 1, [host, direct]);
    int first = host.Peers.Single();
    using var lan = new Endpoint(host.Key);
    Endpoint[] members = [host, direct, lan];
    Pump("LAN join", () => lan.Peers.Count == 1 && host.Peers.Count == 2, members, 9);
    int second = host.Peers[1];
    Check(first != second, "Peers shared an identifier");
    Console.WriteLine("OK  Two guests joined a single host by IPv4 with port and by LAN code");

    using (var wrong = new Endpoint(host.Invite[..^7] + host.WrongKey))
    {
        Pump("Wrong key rejection", () => wrong.Drops.Count == 1, [.. members, wrong]);
        Check(wrong.Peers.Count == 0 && host.Peers.Count == 2 && host.Drops.Count == 0,
            "Incorrect invitation admitted or affected an existing player");
    }
    using (var secondHost = new Endpoint())
    {
        Check(!secondHost.Discovery, "A second listener unexpectedly claimed the discovery port");
        using var secondGuest = new Endpoint(secondHost.Invite);
        Pump("Direct fallback", () => secondGuest.Peers.Count == 1, [secondHost, secondGuest]);
    }
    Console.WriteLine("OK  Wrong room key rejected, full address works with UDP port busy");

    var world = new byte[RoomLink.MaxFrame];
    var inventory = new byte[775_301];
    new Random(12).NextBytes(world);
    new Random(34).NextBytes(inventory);
    byte[] chat = Encoding.UTF8.GetBytes("Ферма Ёжика");
    Check(host.Link.Send(first, world) && host.Link.Send(first, chat) &&
          direct.Link.Send(direct.Peers.Single(), inventory) &&
          lan.Link.Send(lan.Peers.Single(), chat) && host.Link.Send(second, inventory),
          "Reliable send refused");
    Pump("Large reliable transfers", () => direct.Inbox.Count >= 2 && lan.Inbox.Count >= 1 &&
        host.Inbox.Count >= 2, members, 10);
    Check(direct.Inbox.Count == 2 && direct.Inbox[0].Data.SequenceEqual(world) &&
          direct.Inbox[1].Data.SequenceEqual(chat) && lan.Inbox.Single().Data.SequenceEqual(inventory) &&
          host.Inbox.Single(m => m.Peer == first).Data.SequenceEqual(inventory) &&
          host.Inbox.Single(m => m.Peer == second).Data.SequenceEqual(chat), "Corrupt or misrouted payload");
    Console.WriteLine("OK  4 MiB download, 775301-byte upload, Cyrillic, ordering and per-peer routing");

    direct.Dispose();
    Pump("Guest left", () => host.Drops.Count == 1, members);
    Check(host.Drops.Single().Peer == first && !host.Link.Send(first, chat), "Stale peer after leave");
    using var retry = new Endpoint(host.Invite);
    Pump("Guest rejoined", () => retry.Peers.Count == 1 && host.Peers.Count == 3, [host, lan, retry]);
    int replacement = host.Peers[2];
    Check(replacement != first && host.Link.Send(replacement, chat), "Peer ID reused or kick send failed");
    host.Link.Close(replacement);
    Pump("Kick", () => retry.Drops.Count == 1, [host, lan, retry]);
    Check(retry.Inbox.Single().Data.SequenceEqual(chat), "Final kick message lost");
    Check(lan.Drops.Count == 0 && host.Link.Send(second, chat), "Unaffected guest lost connection");
    host.Dispose();
    Pump("Host quit", () => lan.Drops.Count == 1, [lan]);
    Check(lan.Inbox.Last().Data.SequenceEqual(chat), "Final host message lost");
    lan.Dispose();
    using var restarted = new DirectTransport();
    restarted.Host(RoomLink.GenerateCode(), host.Port);
    Check(restarted.DiscoveryAvailable, "Discovery port not released on host shutdown");
    Console.WriteLine("OK  Leave, rejoin, kick, unaffected guest, host shutdown and same-port restart");
}

static void CheckCapacity()
{
    using var host = new Endpoint();
    var rooms = new List<Endpoint> { host };
    try
    {
        for (int i = 0; i < RoomLink.MaxGuests; i++) rooms.Add(new Endpoint(host.Invite));
        Pump("Room capacity", () => host.Peers.Count == RoomLink.MaxGuests &&
            rooms.Skip(1).All(g => g.Peers.Count == 1), rooms);
        using var overflow = new Endpoint(host.Invite);
        rooms.Add(overflow);
        Pump("Room full", () => overflow.Drops.Count == 1, rooms);
        Check(host.Peers.Distinct().Count() == 15 && overflow.Peers.Count == 0 && host.Drops.Count == 0,
            "Capacity does not match 16 players including the host");
        Console.WriteLine("OK  15 guests at once, extra guest refused");
    }
    finally { foreach (var endpoint in rooms) endpoint.Dispose(); }
}

static TcpClient StartHandshake(Endpoint host)
{
    var client = new TcpClient { ReceiveTimeout = 2000, NoDelay = true };
    client.Connect(IPAddress.Loopback, host.Port);
    Pump("Server challenge", () => client.Available >= 20, [host]);
    var challenge = new byte[20];
    client.GetStream().ReadExactly(challenge);
    Check(BinaryPrimitives.ReadInt32LittleEndian(challenge) == 16, "Unexpected challenge size");
    return client;
}

static void CheckRejection()
{
    using var host = new Endpoint();
    using var guest = new Endpoint(host.Invite);
    Pump("Good join", () => guest.Peers.Count == 1, [host, guest]);
    foreach (int length in new[] { -1, RoomLink.MaxFrame + 1 })
    {
        using var raw = StartHandshake(host);
        byte[] header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, length);
        raw.GetStream().Write(header.AsSpan(0, 2));
        host.Link.Poll();
        Check(!raw.Client.Poll(0, SelectMode.SelectRead), "Incomplete header processed");
        raw.GetStream().Write(header.AsSpan(2));
        Pump("Invalid frame rejection", () => raw.Client.Poll(0, SelectMode.SelectRead), [host, guest]);
        Check(raw.Available == 0, "Invalid frame resulted in a reply");
    }
    Check(host.Inbox.Count == 0 && host.Peers.Count == 1 && host.Drops.Count == 0,
        "Invalid frame reached application");
    Console.WriteLine("OK  Split headers, negative and oversized TCP frames isolated");

    using var stalled = StartHandshake(host);
    using var missing = new Endpoint(host.WrongKey);
    var timer = Stopwatch.StartNew();
    Pump("Short code timeout", () => missing.Drops.Count > 0, [host, guest, missing], 10);
    Check(timer.Elapsed.TotalSeconds >= 6 && missing.Drops.Single().Peer == 0 && missing.Peers.Count == 0,
        "Unknown LAN code should time out");
    // Discard any heartbeat frames sent while awaiting a response.
    bool Closed()
    {
        while (stalled.Client.Poll(0, SelectMode.SelectRead))
            if (stalled.GetStream().ReadByte() == -1) return true;
        return false;
    }
    Pump("Handshake timeout", Closed, [host, guest], 12);
    Check(timer.Elapsed.TotalSeconds >= 14 && host.Peers.Count == 1 && host.Drops.Count == 0 &&
          guest.Drops.Count == 0 && guest.Link.Send(guest.Peers.Single(), [42]), "Handshake timeout affected room");
    Pump("Live guest after timeout", () => host.Inbox.Count == 1, [host, guest]);
    Check(host.Inbox.Single().Data.SequenceEqual(new byte[] { 42 }), "Heartbeat delivered as payload");
    Console.WriteLine("OK  LAN discovery timeout, stalled handshake expiry and idle guest heartbeats");
}

CheckFormat();
CheckRoom();
CheckCapacity();
CheckRejection();

sealed class Endpoint : IDisposable
{
    readonly DirectTransport tcp = new();
    public RoomLink Link { get; }
    public string Key { get; }
    public string WrongKey => (Key[0] == 'A' ? "B" : "A") + Key[1..];
    public int Port { get; }
    public string Invite => $"127.0.0.1:{Port}#{Key}";
    public bool Discovery => tcp.DiscoveryAvailable;
    public readonly List<int> Peers = new();
    public readonly List<(int Peer, byte[] Data)> Inbox = new();
    public readonly List<(int Peer, string Reason)> Drops = new();

    public Endpoint(string invitation = null)
    {
        if (invitation == null)
        {
            using var reservation = new TcpListener(IPAddress.Any, 0);
            reservation.Start();
            Port = ((IPEndPoint)reservation.LocalEndpoint).Port;
            reservation.Stop();
            Key = RoomLink.GenerateCode();
            tcp.Host(Key, Port);
        }
        else Key = tcp.Join(invitation);
        Link = new RoomLink(tcp, invitation == null, Key);
        Link.Connected += Peers.Add;
        Link.Received += (id, bytes) => Inbox.Add((id, bytes));
        Link.Disconnected += (id, reason) => Drops.Add((id, reason));
    }

    public void Dispose() => Link.Dispose();
}
