# Multiplayer integration test

Use three disposable Standalone game directories and separate temporary player profiles. The test driver creates a ranch, changes inventory, saves and quits. Keep it out of your normal Mods directory and release archives.

From this directory, build the test driver with the same SDK, Managed and .NET 4.7.2 paths as the mod.

```sh
python3 build-driver.py SDK Managed NET472 ../../output/SRMP.dll TEMP
```

1. Prepare sibling game directories named `host`, `guest` and `third` with fresh profiles. Use setup to install the same release into each copy. Check that `SRMP/srmultiplayer.dat` exists and leave player data empty.
2. Place the compiled `ZIntegration.dll` beside `Mods/SRMP.dll` in each copy. Disable external traffic and leave loopback available. On Linux, use separate Proton prefixes with a shared Xvfb display and isolated network namespace.
3. Launch each command from its matching directory, in parallel. Replace TESTID with the same fresh numeric identifier in all three commands.

```text
SlimeRancher.exe -batchmode -nographics -logFile ./unity.log -srmpTest host TESTID 3
SlimeRancher.exe -batchmode -nographics -logFile ./unity.log -srmpTest guest TESTID 3
SlimeRancher.exe -batchmode -nographics -logFile ./unity.log -srmpTest third TESTID 3
```

For two processes, omit the third command and change the final argument to 2. Verify a PASS marker in each log and the matching `done.host`, `done.guest` and, for three players, `done.third` files in the shared `probes/TESTID` directory. Inspect logs for exceptions. Unavailable Steam and external services are expected in this isolated test.

The driver checks animation loading, the default console state, language selection and persistence, chat and Slimepedia messages. The host checks a silo with an empty slot, a partial withdrawal, a duplicate request, reopening the pause menu and a destroyed object.

The driver opens the map on each peer at the ranch, checks that the visible nicknames match the roster and do not overlap, and checks the host’s map again while a guest rejoins.

On each guest the driver forces the periodic phase tree update immediately after client shutdown, while the ranch scene still exists. Each tick must include at least one inactive tree without a resource model and finish without an exception. The returning guest must complete two ticks (leaving and host shutdown). In a three-player session the removed guest must complete one. Check the logs for `shutdown phase tick completed`.

A test-only Harmony patch interrupts five guest inventory deductions. The driver checks rollback, then expels six tabby slimes and compares object counts, ownership and network identifiers across processes. The guest leaves and rejoins by short code with seven carrots restored. In the three-process test the host removes the other guest. All processes must return to the menu with the session cleared.
