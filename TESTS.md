# SRMP+ test report 26.12.9

**Multiplayer tested.** Hikerys confirmed live multiplayer in gameplay. The automated release checks also run real instances of the game with a host and two guests. The two forms of testing are recorded separately below.

**Build checked on 14 December 2026** · Standalone · DLL SHA-256 `87331d5660363b70ca20e1f405ae87265a4b6b6e5d933d613e48cdb68f652a01`.

## Setup and automated checks

| Check | Result |
| --- | --- |
| Graphical setup | The Linux installer downloaded the upstream archive, verified it, installed the six dependencies and the embedded mod, and backed up replaced files in a temporary game directory. The Windows executable ran under Wine against a prepared directory. Both installed the exact DLL identified above. |
| Installer tests | Five checks passed for first install, updates, repeat runs, failed downloads, damaged files, rollback after a simulated write failure and selecting the wrong directory. |
| Python | Six tests passed for translations, placeholders, language switching, calendar versions and release validation. |
| OfflineChecks | The assembly, resources, version, credits, nickname validation, Cyrillic strings, console filters, inventory parsing and save recovery passed. |
| DirectChecks | Eight checks passed. They covered IPv4 and short codes, wrong keys, UDP port conflicts, a 4 MiB transfer, ordering, leaving and rejoining, removal, timeout handling and a host restart. The network test accepted 15 guests and refused an extra guest. |
| SteamChecks | Invitation formatting, account IDs, reassembly of 4 MiB messages, interleaved fragments and malformed input passed in the offline test harness. |

## In-game multiplayer

The automated scenario runs the Windows edition of Slime Rancher in three processes under Proton, with independent test profiles, a shared loopback network and graphics disabled. The game uses the verified installer output. A separate test driver coordinates play. It is excluded from the player downloads.

All three processes passed and returned to the main menu. The driver checked local animations, the closed-by-default console, nicknames, position and animation synchronization, language changes, chat, Slimepedia messages and silo withdrawals. Five interrupted inventory deductions rolled back. All three processes reported identical network IDs for six tabby slimes.

A guest returned to the menu, rejoined using a short code and recovered seven carrots. Chat continued to work after the rejoin. The host removed the other guest and closed the room. All three logs contained a PASS marker and no unhandled C# exceptions.

## Scope and observations

- The live multiplayer confirmation comes from Hikerys. The automated test of this DLL used Direct on one computer. Steam invitation and message handling were checked separately with offline tests.
- A guest logged a duplicate actor ID during world loading. The handler skipped the duplicate. The six test slimes remained consistent across all players.
- Unity logged camera texture cleanup messages on exit. Missing external services and telemetry connections are expected with the isolated test network.
- The 15-guest limit was tested at the transport layer. The full game scenario used three players. The Windows graphical installer was checked through Wine. Native Windows and SRML gameplay are outside this automated run.

See BUILD.md and integration/unity/README.md in the source archive for reproduction steps.
