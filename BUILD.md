# Building SRMP+

[Player guide](README.md) · [Test report](TESTS.md) · [License](LICENSE)

## Dependencies

- Python 3.9 or later for the build scripts.
- A directory with one .NET SDK. The checks use SDK 10.
- .NET Framework 4.7.2 reference assemblies. Proton includes these under `files/share/wine/mono/wine-mono-*/lib/mono/4.7.2-api`.
- The Windows game's `SlimeRancher_Data/Managed` directory with the Standalone loader installed. Use the player installer in a local test copy if needed.
- A compatible [Assembly-CSharp_publicized.dll](https://github.com/TheanMcGarity/SRMPContiuned/tree/c9b72140aa82b63e6cb545b8ca21d4aefadbfa5c/Libs) in `Libs`. For the optional SRML build, also provide `Libs/SRML.dll`.
- Go 1.25 or newer to build the graphical setup tools. They use the standard library. The release was built on Linux x64 with Go 1.27.5.

## Reproduce the release

Set `DOTNET_ROOT` to the SDK root, `MANAGED` to the game's Managed directory and `NET472` to the reference directory. Run from the project root.

```sh
export PATH="$DOTNET_ROOT:$PATH"
python3 -B build-standalone.py --rebuild "$DOTNET_ROOT" "$MANAGED" "$NET472" output/SRMP.dll
python3 -B -m unittest discover -s tests -v
dotnet run --project tests/OfflineChecks.csproj -- output/SRMP.dll "$MANAGED"
dotnet run --project direct-tests/DirectChecks.csproj
dotnet run --project integration/steam/SteamChecks.csproj -p:Managed="$MANAGED"
python3 -B package.py
```

OfflineChecks reads the built assembly. DirectChecks opens local TCP sockets and uses UDP 16501. SteamChecks exercises invites and message handling offline. The [game test driver](integration/unity/README.md) belongs in disposable test profiles only.

For MSBuild, pass `-p:Managed="$MANAGED"` and, when needed, `-p:FrameworkPathOverride="$NET472"`. Release, Standalone and Debug target UnityCoreMod. The SRML configuration is a separate compile target. The published installers use Standalone.

## Version and release checks

The canonical version is in `SRMP/modinfo.json`. A successful new build without `--rebuild` increments the monthly counter in `YY.M.N`, using Moscow time. At the start of a new month the counter restarts at 1. Use `--rebuild` for repeat builds. Compilation updates the menu, metadata and both guides together. Keep the loader filename `SRMP.dll`, the data directory and profile keys stable.

Before packaging a new release, test the DLL, update the version and DLL hash in TESTS.md and review the modification date and credits. The packager checks the build receipt, the embedded manifest, guide versions and test report. It runs the Go tests, builds both graphical installers and verifies the archives. Its build area is temporary. To work on Go code independently, copy the built DLL into `installer/SRMP.dll` and run `go test ./...` from that directory.

Publish the two player ZIPs, Source ZIP and versioned SHA256SUMS file from `output` together. Keep the matching source available at no additional cost. The unversioned checksum is for the local DLL only. Never upload game files, player profiles, backups or the contents of Libs.

## Installer behavior

The installer embeds the verified SRMP+ DLL. After confirmation, it checks local dependencies and retrieves an upstream Standalone archive over HTTPS only if needed. The source URLs, size bounds and SHA-256 digests are in `installer/setup.go`. The two upstream archives contain the same six required files. Their multiplayer DLL is read as data for the animation bundle. It is never executed or installed.

Setup only writes the known target files and a backup directory within the selected game folder. It stages and verifies every replacement before applying the changes. If a replacement fails, setup attempts to restore changed files and reports the backup path. A repeated installation with identical files performs no writes or downloads.

## Networking and localization

The host owns the world and player roster. Steam uses the game's SteamNetworkingSockets integration and a private invite code. Direct connections use IPv4 over TCP with optional local discovery. The invitation handshake confirms the shared key using HMAC-SHA256. Direct gameplay traffic is unencrypted. Use trusted networks and keep invitations private.

Source comments are in English. Russian text in the localization keys, protocol messages and multilingual test fixtures is intentional. UI translations live in `SRMP/Custom UI/Localization.cs`. The optional diagnostic console uses the `-srmpConsole` launch argument. See [console commands](SRMP/Console/Console%20Commands.txt).
