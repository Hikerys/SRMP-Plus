# SRMP+ test report 26.12.10

**14 December 2026** · Standalone · DLL SHA-256 `599db2f3fa69e2335d0103569fb2922144d50bf3460fdcbbc622747704f3df85`.

## Phase tree update on disconnect

The previous DLL with the same version logged a NullReferenceException in SpawnResource.UpdateToTime during guest removal. Forcing the ten-second PhaseSiteDirector update just after client shutdown reproduced the same exception on both a guest’s voluntary departure and host shutdown. Each time, eight inactive phase lemon trees had neither a resource model nor an ambiance director. The original method reads the model’s stored water before checking spawn times.

The mod now checks both dependencies before the network ownership checks. Initialized trees still receive their usual updates, including when inactive.

With the rebuilt DLL, the test driver forced the same update on voluntary departure, on removal by the host and when the host closed the room. All three updates completed with eight uninitialized trees each. No C# exceptions appeared in any of the three Unity logs. Unity still reported render texture cleanup messages on exit.

## Map nicknames

The visual checks used the earlier 26.12.10 DLL, before the resource update fix. A Windows game client running under Proton’s Wine on Linux joined a local Direct session with a second instance. The host rendered the map in a virtual display. Tests used disposable profiles with no external network access.

Five screenshots at 800×600 and 1440×900 covered two players together at the ranch, separate positions, a zoom change and reopening the map with a 30-character Cyrillic nickname. The visual test unlocked the map and moved the guest marker to sample different terrain. The game’s OpenSans SDF font displayed the Cyrillic names, including Ё. When the two markers coincided, the names appeared above and below them. The room panel stayed hidden while viewing the map.

For each screenshot, the brightest text pixel and median luminance inside each plate gave contrast ratios of 12.2–12.3 to 1 for the local player and 15.3–15.8 to 1 for the guest. These are measurements of the sampled areas, not a guarantee for every display.

## Automated checks

- Six Python tests passed for localization, versioning and release validation.
- OfflineChecks verified assembly and menu versions, embedded resources, nicknames, Cyrillic chat, console filters, inventory parsing and save recovery.
- Eight DirectChecks passed, including joining, leaving, reconnecting, timeouts, transfer ordering and the 15-guest limit.
- SteamChecks passed offline invitation and message reassembly tests.
- Five Go installer tests passed for installation, updates, download verification, rollback and directory validation.

## In-game multiplayer

The integration driver ran the game headlessly with a host and two guests in separate test profiles. Each process checked that the map showed all three nicknames without overlapping labels. The host opened the map again with two players and kept it open during the guest’s return. The third nickname appeared without reopening the map.

The scenario also checked animation, chat, language changes, silo withdrawals, inventory rollback, synchronized actor IDs, rejoining with seven carrots, guest removal and returning to the main menu. All three processes reached PASS.

These runs used local Direct connections. Live Steam sessions, native Windows, SRML and a full 16-player map were outside this test. Installer tests used fixtures. See BUILD.md and integration/unity/README.md for reproduction steps.
