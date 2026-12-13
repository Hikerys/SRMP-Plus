using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.Loader;
using System.Text;
using SRMultiplayer;

if (args is not [var file, var managed])
    throw new ArgumentException("Expected paths to the built SRMP.dll and the game's Managed directory.");

TestPlayerSave();
TestAssembly(file);
TestChatCodec(file, managed);

static void TestFilters(Assembly assembly)
{
    const string fromHost = "[SRMP+][12:13:14][SERVER] Hello";
    var type = assembly.GetType("SRMultiplayer.ConsoleFilter", true)!;
    var filter = Activator.CreateInstance(type, nonPublic: true)!;
    const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var channel = type.GetMethod("Channel", BindingFlags.Static | BindingFlags.NonPublic)!.CreateDelegate<Func<string, string>>();
    var setEnabled = type.GetMethod("SetEnabled", flags)!.CreateDelegate<Action<string, bool>>(filter);
    var accept = type.GetMethod("Accept", flags)!.CreateDelegate<AcceptLog>(filter);
    Check(channel(fromHost) == "SERVER", "Lost the channel prefix.");
    foreach (string malformed in new[] { "", "[SRMP+]", "[SRMP+][", "[SRMP+][12:13:14][", "OTHER" })
        Check(channel(malformed) == "", "Malformed prefix treated as a channel.");
    setEnabled("server", false);
    setEnabled("server", false);
    Check(!accept("Log", fromHost, out _), "Blocked channel visible.");
    setEnabled("SERVER", true);
    Check(accept("Log", fromHost, out int count) && count == 0, "Channel still muted.");
    Check(!accept("Log", fromHost, out _) && !accept("Log", fromHost, out _), "Duplicate visible.");
    Check(accept("Warning", fromHost, out count) && count == 2, "Wrong repeat count.");
    setEnabled("Log", false);
    Check(!accept("Log", "Hello", out _), "Blocked type visible.");
    Check(accept("Log", "[SRMP+][12:13:14][Console] OK", out _), "Console replies suppressed.");
    Console.WriteLine("Console tags, filters and repeated messages passed.");
}

static void TestPlayerSave()
{
    var folder = Directory.CreateTempSubdirectory("srmp-save-check-");
    try
    {
        var path = Path.Combine(folder.FullName, "a.player");
        PlayerSaveFile.Write(path, stream => WriteText(stream, "first"));
        try
        {
            PlayerSaveFile.Write(path, stream =>
            {
                WriteText(stream, "partial");
                throw new IOException("injected write failure");
            });
            throw new InvalidOperationException("The injected write failure did not escape.");
        }
        catch (IOException error) when (error.Message == "injected write failure") { }

        Check(File.ReadAllText(path) == "first", "A failed save damaged the previous contents.");
        PlayerSaveFile.Write(path, stream => WriteText(stream, "updated"));
        Check(File.ReadAllText(path) == "updated", "A valid save did not replace the previous contents.");
        Check(folder.GetFiles().Length == 2 && File.ReadAllText(path + ".bak") == "first",
            "The previous verified save was not retained.");
        PlayerSaveFile.Write(path, stream => WriteText(stream, "updated"));
        Check(File.ReadAllText(path + ".bak") == "first", "Duplicate writes rotated the backup.");
        static void Validate(byte[] bytes)
        {
            if (bytes.Length < 4) throw new InvalidDataException("truncated");
        }
        File.WriteAllText(path, "x");
        byte[] restored = PlayerSaveFile.Read(path, Validate, out bool recovered);
        Check(recovered && Encoding.UTF8.GetString(restored) == "first", "Backup not selected.");
        PlayerSaveFile.Write(path, stream => WriteText(stream, "next"), Validate);
        Check(File.ReadAllText(path + ".bak") == "first" && File.ReadAllText(path) == "next",
            "Recovery overwrote a good backup with a bad primary.");
        try
        {
            PlayerSaveFile.Write(path, stream => WriteText(stream, "x"), Validate);
            throw new InvalidOperationException("Bad save accepted.");
        }
        catch (InvalidDataException) { }
        Check(File.ReadAllText(path) == "next", "Invalid save replaced valid data.");
        Check(folder.GetFiles("*.tmp").Length == 0, "A temporary save was not cleaned up.");
        foreach (var invalid in new[] { "../other", "two/parts", "two\\parts", "Z:drive", ".", "..", "" })
            Check(!PlayerSaveFile.IsWorldFileName(invalid), "The world name accepted an unsafe path.");
        Check(PlayerSaveFile.IsWorldFileName("20261206234824_Ферма"), "A normal save name was rejected.");
        Console.WriteLine("Atomic sidecar save, failed-write rollback, and filename validation passed.");
    }
    finally
    {
        folder.Delete(recursive: true);
    }
}

static void TestAssembly(string file)
{
    using var stream = File.OpenRead(file);
    using var reader = new PEReader(stream);
    var metadata = reader.GetMetadataReader();
    var version = metadata.GetAssemblyDefinition().Version;
    Check(version.Major < 100 && version.Minor is >= 1 and <= 12 && version.Build >= 1 && version.Revision == 0,
        "Expected a calendar build version YY.M.N.0.");
    var names = metadata.ManifestResources
        .Select(resource => metadata.GetString(metadata.GetManifestResource(resource).Name)).ToHashSet();
    Check(names.SetEquals(["SRMultiplayer.modinfo.json"]),
        "Only mod metadata should be embedded.");
    Check(metadata.TypeDefinitions.Any(h => metadata.GetString(metadata.GetTypeDefinition(h).Name) == "MainStandalone"),
        "Standalone loader entry point missing.");
    var forbidden = new[] { "NetBigInteger", "NetUPnP", "NetworkClientUI", "NetworkHostUI", "EOSSDK", "EpicSDK", "Epic.OnlineServices", "EpicApplication", "xaudio2_9redist" };
    var binary = File.ReadAllBytes(file);
    foreach (var name in forbidden)
        Check(binary.AsSpan().IndexOf(Encoding.ASCII.GetBytes(name)) < 0 &&
            binary.AsSpan().IndexOf(Encoding.Unicode.GetBytes(name)) < 0, "Old network dependency found: " + name);
    Console.WriteLine($"SRMP+ {version.ToString(3)} assembly, resource list and removal of the old SDK verified.");
}

static void TestChatCodec(string file, string managed)
{
    AssemblyLoadContext.Default.Resolving += (context, name) =>
    {
        var dependency = Path.Combine(managed, name.Name + ".dll");
        return File.Exists(dependency) ? context.LoadFromAssemblyPath(Path.GetFullPath(dependency)) : null;
    };
    var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(file));
    TestFilters(assembly);
    TestInventory(assembly);
    var version = assembly.GetName().Version!.ToString(3);
    var globals = assembly.GetType("SRMultiplayer.Globals", true)!;
    Check((string)globals.GetField("DisplayVersion")!.GetRawConstantValue()! == version, "Menu version mismatch.");
    var encode = globals.GetMethod("EncodeVersion", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Func<string, int>>();
    var format = globals.GetMethod("FormatVersion", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Func<int, string>>();
    Check(format(30000) == "legacy", "Unrecognized legacy handshake.");
    foreach (string sample in new[] { version, "27.1.1", "27.2.100", "27.2.65534" })
        Check(format(encode(sample)) == sample, "Network version mismatch for " + sample);
    Check(assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company == "Hikerys" &&
        assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright.Contains("2021 Saty") == true &&
        assembly.GetCustomAttribute<AssemblyTitleAttribute>()?.Title == "SRMP+" &&
        assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product == "SRMP+" &&
        assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion == version &&
        assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version == version + ".0",
        "Unexpected product or file version.");
    using var metadata = System.Text.Json.JsonDocument.Parse(assembly.GetManifestResourceStream("SRMultiplayer.modinfo.json")!);
    Check(metadata.RootElement.GetProperty("name").GetString() == "SRMP+" &&
        metadata.RootElement.GetProperty("author").GetString() == "Hikerys" &&
        metadata.RootElement.GetProperty("version").GetString() == version, "Unexpected package metadata.");
    var session = assembly.GetType("SRMultiplayer.Networking.MultiplayerSession", true)!;
    var validName = session.GetMethod("ValidName")!.CreateDelegate<Func<string, bool>>();
    Check(validName("Ёжик 2") && validName("Ya_123-45") && validName(new string('a', 30)) &&
        !validName("   ") && !validName("a\nb") && !validName("<b>abc</b>") && !validName(new string('a', 31)),
        "Nickname validation failure.");
    Console.WriteLine("SRMP+ metadata and nickname validation verified.");
    var type = assembly.GetType("Lidgren.Network.NetBuffer", throwOnError: true)!;
    object buffer = Activator.CreateInstance(type, nonPublic: true)!;
    const string text = "Привет, Ёжик! Встречаемся на ферме.";
    type.GetMethod("Write", new[] { typeof(string) })!.Invoke(buffer, new object[] { text });
    Check(Equals(type.GetMethod("ReadString", Type.EmptyTypes)!.Invoke(buffer, null), text),
        "The chat codec did not preserve Cyrillic text.");
    Console.WriteLine("Cyrillic round trip through the fork's chat string codec passed.");
}

static void WriteText(Stream stream, string text)
{
    byte[] data = Encoding.UTF8.GetBytes(text);
    stream.Write(data, 0, data.Length);
}

static void Check(bool success, string failure)
{
    if (!success)
        throw new InvalidOperationException(failure);
}

static void TestInventory(Assembly assembly)
{
    var inventory = assembly.GetType("SRMultiplayer.GuestInventory", true)!;
    var validate = inventory.GetMethod("Validate", BindingFlags.NonPublic | BindingFlags.Static)!
        .CreateDelegate<Action<byte[]>>();
    // Legacy format, hunter in slot two and water in slot five.
    byte[] valid = Convert.FromHexString("0200000000050000000500000000013300010000000000000130002800000000010300000003000000000000");
    validate(valid);
    void Reject(byte[] bytes)
    {
        try { validate(bytes); throw new Exception("Invalid inventory accepted."); }
        catch (InvalidDataException) { }
    }
    for (int i = 0; i < valid.Length; i++) Reject(valid[..i]);
    Reject([..valid, 0]);
    foreach (var (index, value) in new (int, byte)[] { (0, 3), (4, 9), (5, 6), (9, 255), (13, 2), (20, 255), (32, 0) })
    {
        var bad = valid.ToArray();
        bad[index] = value;
        Reject(bad);
    }
    Console.WriteLine("Legacy inventory loaded. Invalid modes, slot counts, amounts and truncation rejected.");
}

delegate bool AcceptLog(string type, string text, out int duplicates);
