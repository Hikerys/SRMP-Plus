// Offline only. Exercise the exact codec used by the game without calling Steam.
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using SRMultiplayer.PlusNet;
using Steamworks;

static void Check(bool success, string reason)
{
    if (!success) throw new InvalidOperationException(reason);
}

foreach (uint id in new uint[] { 1, 0x1234ABCD, uint.MaxValue })
{
    string key = RoomLink.GenerateCode();
    var code = SteamTransport.FormatCode(id, key);
    Check(code.Length == 18 && SteamTransport.ParseCode(" " + code.ToLowerInvariant() + " ", out var read) == id &&
          read == key, "Steam code round trip failed.");
    var steamId = new CSteamID(new AccountID_t(id), EUniverse.k_EUniversePublic, EAccountType.k_EAccountTypeIndividual);
    Check((uint)steamId.GetAccountID() == id && steamId.BIndividualAccount() && steamId.GetUnAccountInstance() == 1, "Wrong Steam account type.");
}
foreach (var code in new[] { null, "", "S-0-ABCD234", "S-00000000-ABCD234", "S-0000000G-ABCD234",
         "S-12345678-ABCD23+", "S-12345678-ABCD2345", "S-12345678-ABC", "X-12345678-ABCD234" })
{
    try { SteamTransport.ParseCode(code, out _); throw new Exception("Invalid Steam code accepted."); }
    catch (FormatException) { }
}
Console.WriteLine("Steam invite format, invalid codes and Steam account conversion passed.");

Check(Marshal.OffsetOf<SteamNetworkingMessage_t>("m_pData") == IntPtr.Zero &&
      Marshal.OffsetOf<SteamNetworkingMessage_t>("m_cbSize") == IntPtr.Size, "Steam message layout changed.");
const int chunk = SteamTransport.Chunk;
var wire = new byte[chunk + SteamTransport.Header];
Check(wire.Length <= Constants.k_cbMaxSteamNetworkingSocketsMessageSizeSend, "Segment exceeds Steam limit.");
var reader = new SteamTransport.FrameReader();
unsafe bool Read(int length, out byte[] result)
{
    fixed (byte* pointer = wire) return reader.Append((IntPtr)pointer, length, out result);
}

var random = new Random(300);
foreach (int length in new[] { 1, 65535, chunk - 1, chunk, chunk + 1, 2 * chunk, RoomLink.MaxFrame })
{
    var frame = new byte[length];
    random.NextBytes(frame);
    byte[] result = null;
    for (int offset = 0; offset < length; offset += chunk)
    {
        int n = SteamTransport.WriteChunk(frame, offset, wire);
        Check(Read(n, out result), "Valid Steam segment rejected.");
        if (offset + chunk < length)
        {
            Check(result == null, "Incomplete Steam message emitted.");
            byte[] update = { 7, 9 };
            Check(Read(SteamTransport.WriteChunk(update, 0, wire), out var single) && single.SequenceEqual(update),
                "A single update interleaved with a snapshot was lost.");
        }
    }
    Check(frame.SequenceEqual(result), "Steam reassembly changed payload.");
}

int first = SteamTransport.WriteChunk(new byte[chunk + 1], 0, wire);
Check(!Read(7, out _) && !Read(first - 1, out _), "Truncated segment accepted.");
BinaryPrimitives.WriteInt32LittleEndian(wire, RoomLink.MaxFrame + 1);
Check(!Read(first, out _), "Oversized Steam frame accepted.");
BinaryPrimitives.WriteInt32LittleEndian(wire, 2 * chunk);
BinaryPrimitives.WriteInt32LittleEndian(wire.AsSpan(4), chunk);
Check(!Read(first, out _), "Missing first chunk accepted.");
BinaryPrimitives.WriteInt32LittleEndian(wire.AsSpan(4), 0);
Check(Read(first, out _) && !Read(first, out _), "Duplicate first chunk accepted.");
Console.WriteLine("Steam frame layout, 4 MiB reassembly, interleaving and malformed segments passed (offline).");
