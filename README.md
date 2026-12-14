# SRMP+ 26.12.10

[Русский](README-RU.md) · **English** · [Download](#download) · [Comparison](#compare) · [Install](#setup) · [Play](#play) · [Troubleshooting](#help)

**SRMP+** brings co-op to the first *Slime Rancher*. One player hosts a ranch and up to 15 guests join through Steam, a local network or a VPN. The host keeps the world save. Each guest has a separate profile and inventory.

**Hikerys** maintains this independent fork of **SatyPardus**’s original SRMP. It builds on [SRMP Continued](https://github.com/TheanMcGarity/SRMPContiuned). See [full credits and licenses](CREDITS.md).

> SRMP+ is an unofficial mod subject to the [Fan Content Policy](https://www.slimerancher.com/fan-content-policy/). Monomi Park has neither approved nor endorsed it. Some materials belong to Monomi Park, LLC. © Monomi Park LLC.

<a id="download"></a>
## Download

**[Windows x64](https://github.com/Hikerys/SRMP-Plus/releases/download/26.12.10/SRMP-Plus-26.12.10-Windows.zip)** · **[Linux x64 with Proton](https://github.com/Hikerys/SRMP-Plus/releases/download/26.12.10/SRMP-Plus-26.12.10-Linux.zip)** · [All release files](https://github.com/Hikerys/SRMP-Plus/releases)

Use the same installer for a fresh game or an update. It handles the loader and animations automatically. You need the Windows edition of the first Slime Rancher. Everyone in the room must run the same SRMP+ version.

<a id="setup"></a>
## Install

1. **Close the game.** Download the ZIP for your operating system and extract it to a new folder.
2. **Double-click the installer.** On Windows, open `Install-SRMP-Plus.exe`. On Linux, open `Install-SRMP-Plus`.
3. **Select `SlimeRancher.exe`.** To locate it, right-click the game in your Steam library and choose **Manage → Browse local files**. If you place the installer next to the game executable, it detects the folder automatically.
4. **Check the folder and confirm.** If files are missing, setup downloads about 1.4 MB from GitHub, checks SHA-256 hashes and backs up replaced files in `SRMP-Backups`. Wait for the confirmation message.
5. **Launch the game.** Save a nickname of up to 30 characters in the SRMP+ panel. Check that the version matches your friends’ copies.

On Linux, open the installer on your desktop. If it does not start, open its file properties and allow execution as a program. The dialogs use Zenity or KDialog. Launch the game itself through Proton.

Back up any important ranches before installing. Setup updates only the mod DLL, five Standalone libraries and the animation file. If you use another mod loader, check its compatibility with UnityCoreMod first.

<a id="compare"></a>
## How SRMP+ compares

This comparison uses the linked source revisions of [Saty’s original SRMP](https://github.com/TheanMcGarity/SRMPContiuned/tree/fdd4c7bac70496b7dd0a6721e3735132f873ff69) and [SRMP Continued](https://github.com/TheanMcGarity/SRMPContiuned/tree/c9b72140aa82b63e6cb545b8ca21d4aefadbfa5c).

| Feature | Original SRMP | SRMP Continued | SRMP+ |
| --- | --- | --- | --- |
| Achievements for hosts and guests | Disabled in co-op | Disabled in co-op | **Enabled** |
| Connection options | IP and LAN discovery via Lidgren | Epic Online Services lobbies | Steam friends, LAN, IPv4 or VPN |
| Steam friend connections | No | No | Yes, using an `S-…` code |
| Epic device registration | No | Yes | No |
| Panel language | English | English | English, Russian or automatic |
| Nicknames starting with a Cyrillic letter | No | No | Yes, spaces and hyphens also allowed |
| Text chat | Yes | Yes | Yes, with Cyrillic support and localized system messages |
| Guest vacpack | Local file | Local file | Validated writes and `.bak` recovery |
| Standalone console | Opens with the mod | Opens with the mod | Optional with `-srmpConsole` |

<a id="play"></a>
## Play together

**Host** — start or load a ranch and press **Esc**. Select **Steam** or **Direct**, then **Host game → Copy**. Send the invitation privately to your friends and resume the game.

**Guest** — stay on the main menu. Save your nickname and select **Paste → Join**. There is no need to load your own ranch.

| Where you play | What to share |
| --- | --- |
| Over the internet via Steam | The entire code starting with `S-`. Both players must be online and friends on Steam. |
| On the same local network | A seven-character code such as `ABCD234`. Discovery uses UDP 16501. |
| Over a VPN or when discovery fails | A full invitation such as `192.168.1.25:16500#ABCD234`. Choose an IPv4 address the guest can reach. The default port is TCP 16500. |

Each new session gets a new code. Steam invitations contain an account identifier. Direct invitations with an address reveal the host’s IP. Direct TCP traffic is unencrypted. Play with trusted friends and keep invitations private.

- The map shows your nickname in gold and your friends’ names in white below their avatars. When players are close together, some names move above the avatars.
- **F3** toggles compact view. **F4** collapses or expands the panel. **Enter** opens chat and sends a message.
- In the expanded panel choose **Auto**, **Русский** or **English**. Auto follows the game language and defaults to English for languages other than Russian. Messages written by players stay as typed.
- Hosts can remove a player from the pause menu. Use **Save & Quit** to leave. When the host leaves, the room closes.

## Saves and rollback

The host keeps the ranch save. Guest positions are stored on the host’s computer in `SRMP/<world>/<UUID>.json`. A guest’s vacpack is stored locally in `SRMP/<world>.player`. To switch computers, copy **your own** `SRMP` folder, including `userdata.json` and `.bak` backups. Each player needs a unique profile. Changing a nickname preserves the player ID.

To undo setup, close the game and open the relevant `SRMP-Backups/Setup-…` folder. Merge the contents of `original` into the game directory. The file `added.txt` lists files that did not exist before installation. For a full uninstall, remove only those additions. Keep your personal profiles and ranches.

<a id="help"></a>
## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Download failed | Check your connection to GitHub and run setup again. A failed download or hash check leaves your game files unchanged. |
| No SRMP+ panel | Try F4 on the main menu. Check that you selected the first game and have only one multiplayer DLL in `Mods`. |
| Steam option missing | Launch through Steam in online mode and check your friends list. Use Direct for LAN play. |
| Invitation fails | Copy a fresh invitation from the current room. For LAN, try the full invitation with an IP and port. Match the SRMP+ version and other mods. |
| Profile already in use | Restore each player’s own `SRMP/userdata.json`. |
| Vacpack fails to load | Preserve both `.player` and `.player.bak`. If both are damaged, restore a personal backup. |

For diagnostics, check `SRMP/Logs` and `Player.log`. Redact personal data and invitations before sharing logs. Enable the optional console with `-srmpConsole`. Its commands can modify saves, so use a separate test ranch.

## Credits and source

**SRMP+ © 2026 Hikerys · SRMP © 2021 Saty (SatyPardus).** Modified 14 December 2026. Changes cover networking, UI, profiles, saves and setup. The code is distributed under GNU GPL version 3 without warranty. See `LICENSE` or `LICENSE.txt`.

[Contributors](CREDITS.md) · [Third-party notices](THIRD-PARTY.txt) · [Test report](TESTS.md) · [Build guide](https://github.com/Hikerys/SRMP-Plus/blob/main/BUILD.md)

Multiplayer has been tested in live play. The [release page](https://github.com/Hikerys/SRMP-Plus/releases) provides installers, corresponding source and checksums. The game and external components retain their own license terms.
