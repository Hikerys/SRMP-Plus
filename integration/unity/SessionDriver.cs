using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using SRMultiplayer;
using SRMultiplayer.Networking;
using SRMultiplayer.Packets;
using UnityCoreMod;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class IntegrationTest : IUnityMod
{
    public void Load()
    {
        if (!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-srmpTest"))
            return;
        var obj = new GameObject("SRMP+ integration test");
        UnityEngine.Object.DontDestroyOnLoad(obj);
        obj.AddComponent<SessionDriver>();
    }
    public void Unload() { }
}

public sealed class SessionDriver : MonoBehaviour
{
    private string role, folder;
    private const string Host = "Ранчо_1", Guest = "Гость 02", Third = "Третий";
    private const string Message = "Привет, Ёжик!";
    private const string Reply = "Рад видеть!";
    private const string Rejoined = "Снова в игре";
    private int count;
    private float deadline;
    private string marker;
    private bool finished;

    private string Probe(string key) => Path.Combine(folder, key);
    private void Step(string text, int seconds = 165)
    {
        Debug.Log("[TEST] " + role + " " + text);
        marker = text;
        deadline = Time.realtimeSinceStartup + seconds;
    }
    private void Signal(string key, string value = "ok")
    {
        File.WriteAllText(Probe(key + ".tmp"), value);
        File.Move(Probe(key + ".tmp"), Probe(key));
    }
    private bool Has(string key) => File.Exists(Probe(key));
    private void Fail(string text)
    {
        if (finished) return;
        finished = true;
        Debug.LogError("[TEST] FAILED (" + role + ") " + text);
        if (!Has("failed")) File.WriteAllText(Probe("failed"), role + " " + text);
        Application.Quit(1);
    }
    private void Update()
    {
        if (folder == null || finished) return;
        if (Has("failed")) Fail("peer failure");
        else if (Time.realtimeSinceStartup > deadline)
            Fail("timeout " + marker + " scene " + SceneManager.GetActiveScene().buildIndex
                + " players=" + Globals.Players.Count + " game=" + Globals.GameLoaded
                + " sync=" + Globals.ClientLoaded + " kick=" + MultiplayerUI.Instance?.kickData?.data);
    }
    private bool Saw(string expected)
    {
        var list = (IEnumerable)typeof(ChatUI).GetField("messages", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(ChatUI.Instance);
        foreach (var item in list)
            if (((GUIContent)item.GetType().GetField("Content").GetValue(item)).text == expected)
                return true;
        return false;
    }
    private Ammo.Slot[] GuestAmmo()
    {
        var state = SRSingleton<SceneContext>.Instance.PlayerState;
        var model = typeof(PlayerState).GetField("model", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(state);
        var ammo = (IDictionary)model.GetType().GetField("ammoDict", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(model);
        var selected = ammo[PlayerState.AmmoMode.DEFAULT];
        return (Ammo.Slot[])selected.GetType().GetField("slots", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(selected);
    }
    private bool Synced()
    {
        if (!Globals.GameLoaded || !Globals.ClientLoaded || Globals.Players.Count != count) return false;
        string[] names = { Host, Guest, Third };
        return names.Take(count).All(name => Globals.Players.Values.Any(p => p.HasLoaded && p.Username == name));
    }
    private bool Menu() => SceneManager.GetActiveScene().buildIndex == 2 && !Globals.IsMultiplayer;
    private void SaveAndQuit()
    {
        var pause = SRSingleton<PauseMenu>.Instance;
        var quit = typeof(PauseMenu).GetMethod("Quit", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        Step("Quit method=" + quit);
        quit.Invoke(pause, new object[0]);
    }

    private void TestStorage()
    {
        const string id = "test-collector";
        var fake = (NetworkAmmo)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(NetworkAmmo));
        NetworkAmmo.All.Add(id, fake);
        try
        {
            var slots = new[] { new Ammo.Slot(Identifiable.Id.CARROT_VEGGIE, 2) };
            var model = new AmmoModel { slots = slots, usableSlots = 1 };
            HarmonyLib.AccessTools.Field(typeof(Ammo), "ammoModel").SetValue(fake, model);
            var method = HarmonyLib.AccessTools.Method(typeof(NetworkAmmo), "RemoveStored");
            Func<int, int, int> remove = (index, amount) => (int)method.Invoke(null, new object[] { id, index, amount });
            if (remove(-1, 1) != 0 || remove(1, 1) != 0 || remove(0, -1) != 0 ||
                remove(0, 1) != 1 || slots[0].count != 1 || remove(0, 5) != 1 ||
                slots[0] != null || remove(0, 1) != 0)
                throw new Exception("silo removal mismatch");
            Step("silo empty, partial and duplicate removal passed");
        }
        finally { NetworkAmmo.All.Remove(id); }
    }

    private void CheckLanguage()
    {
        if (Loc.Preference != "auto") throw new Exception("unexpected initial override");
        var director = SRSingleton<GameContext>.Instance.MessageDirector;
        var culture = director.GetCulture().TwoLetterISOLanguageName;
        if (Loc.Language != (culture == "ru" ? "ru" : "en")) throw new Exception("wrong default");
        if (role == "guest")
        {
            var original = director.GetCultureLang();
            director.SetCulture(MessageDirector.Lang.EN);
            Loc.Initialize();
            if (Loc.Language != "en") throw new Exception("English auto detection");
            director.SetCulture(original);
            Loc.Initialize();
        }
        Loc.Select("en");
        Loc.Initialize();
        if (Loc.T("Подключиться") != "Join") throw new Exception("language not persisted");
        Loc.Select("ru");
        if (Loc.T("Подключиться") != "Подключиться") throw new Exception("Russian menu");
        Loc.Select("auto");
        if (Loc.Language != (culture == "ru" ? "ru" : "en")) throw new Exception("auto restore");
        Loc.Select(role == "host" ? "ru" : "en");
        Step("language default=" + culture + " selected=" + Loc.Language);
    }

    private static void ToggleMap(bool open)
    {
        var map = SRSingleton<Map>.Instance;
        if (open)
            HarmonyLib.AccessTools.Method(typeof(Map), "OpenMap").Invoke(map, new object[] { ZoneDirector.Zone.NONE });
        else
            HarmonyLib.AccessTools.Method(typeof(Map), "CloseMap").Invoke(map, null);
    }

    private IEnumerator CheckMapNames()
    {
        yield return null;
        yield return null;
        var ui = SRSingleton<Map>.Instance.GetComponentInChildren<MapUI>();
        var names = ui.GetComponentsInChildren<TMPro.TextMeshProUGUI>()
            .Where(t => t.transform.parent.name == "SRMP Map Name").ToArray();
        if (!names.Select(t => t.text).OrderBy(n => n).SequenceEqual(
                Globals.Players.Values.Select(p => p.Username).OrderBy(n => n)))
        {
            Fail("map nicknames mismatch: " + string.Join(", ", names.Select(t => t.text)));
            yield break;
        }
        var bounds = names.Select(t => new Rect(Vector2.zero, t.rectTransform.rect.size)
            { center = t.transform.parent.localPosition }).ToArray();
        for (int i = 0; i < names.Length; ++i)
        {
            if (names[i].raycastTarget || names[i].richText ||
                bounds.Take(i).Any(other => other.Overlaps(bounds[i])))
            {
                Fail("map nickname layout or input mismatch");
                yield break;
            }
        }
        Step("map nicknames passed, players=" + names.Length);
    }

    private IEnumerator TestNotifications()
    {
        bool host = role == "host";
        string notice = host ? "[Система] Вы открыли игру для друзей." : "[System] You joined the game.";
        if (!Saw(notice)) { Fail("localized system message missing"); yield break; }
        if (host)
        {
            var stale = new GameObject("expired food");
            UnityEngine.Object.Destroy(stale);
            yield return null;
            if (Identifiable.IsEdible(stale)) { Fail("destroyed food"); yield break; }
            var pause = SRSingleton<PauseMenu>.Instance;
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var open = typeof(PauseMenu).GetMethod("PauseGame", flags);
            open.Invoke(pause, null);
            open.Invoke(pause, null);
            if (SRInput.Instance.GetInputMode() != SRInput.InputMode.PAUSE)
            { Fail("pause input not active"); yield break; }
            typeof(PauseMenu).GetMethod("UnPauseGame", flags).Invoke(pause, null);
            var discover = typeof(ChatUI).GetMethod("BroadcastDiscovery", flags);
            var id = (PediaDirector.Id)Enum.Parse(typeof(PediaDirector.Id), "PINK_SLIME");
            discover.Invoke(ChatUI.Instance, new object[] { Guest, id, "test" });
        }
        yield return new WaitForSecondsRealtime(1.0f);
        string english = "[System] " + Guest + " unlocked “Pink Slime” in the Slimepedia.";
        if (!host && !Saw(english)) { Fail("missing translated discovery"); yield break; }
        Loc.Select(host ? "en" : "ru");
        if (!Saw(Guest + ": " + Message) || (host && !Saw(english)) || Saw(notice))
        { Fail("language change did not refresh history"); yield break; }
        Loc.Select(host ? "ru" : "en");
        if (!Saw(notice)) { Fail("lost original notification"); yield break; }
        Step("localized chat and Slimepedia passed");
    }

    private static bool cancelNextDebit;
    private static bool DebitProbe()
    {
        if (!cancelNextDebit) return true;
        cancelNextDebit = false;
        throw new InvalidOperationException("test: missing debit");
    }

    private IEnumerator TestShots()
    {
        const Identifiable.Id slime = Identifiable.Id.TABBY_SLIME;
        var scene = SRSingleton<SceneContext>.Instance;
        var before = new System.Collections.Generic.HashSet<int>(Globals.Actors.Keys);
        var shooter = Globals.Players.Values.Single(p => p.Username == Guest).ID;
        Func<NetworkActor[]> spawned = () => Globals.Actors.Values.Where(a => a && a.Ident == (ushort)slime && !before.Contains(a.ID)).ToArray();
        Signal("ready." + role);
        while (!Has("ready.host") || !Has("ready.guest") || (count == 3 && !Has("ready.third"))) yield return null;
        for (int n = 1; n <= 6; n += 5)
        {
            if (role == "guest")
            {
                var vac = scene.Player.GetComponentInChildren<WeaponVacuum>(true);
                var fire = typeof(WeaponVacuum).GetMethod("ExpelAmmo", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                var ammo = scene.PlayerState.Ammo;
                int index = ammo.GetSelectedAmmoIdx();
                if (n == 1)
                {
                    new HarmonyLib.Harmony("srmp.test.debit").Patch(
                        HarmonyLib.AccessTools.Method(typeof(Ammo), "DecrementSelectedAmmo"),
                        prefix: new HarmonyLib.HarmonyMethod(typeof(SessionDriver), nameof(DebitProbe)));
                    int initial = UnityEngine.Object.FindObjectsOfType<Identifiable>().Count(x => x.id == slime);
                    for (int attempt = 0; attempt < 5; attempt++)
                    {
                        GuestAmmo()[index] = new Ammo.Slot(slime, 6);
                        cancelNextDebit = true;
                        try { fire.Invoke(vac, new object[] { new System.Collections.Generic.HashSet<GameObject>() }); }
                        catch (TargetInvocationException e) when (e.InnerException?.Message == "test: missing debit") {}
                        if (cancelNextDebit || GuestAmmo()[index].count != 6 || spawned().Length != 0)
                        { Fail("uncharged actor was published"); yield break; }
                    }
                    yield return null;
                    if (UnityEngine.Object.FindObjectsOfType<Identifiable>().Count(x => x.id == slime) != initial)
                    { Fail("uncharged actor survived"); yield break; }
                    Step("5 interrupted shots rolled back");
                    GuestAmmo()[index] = new Ammo.Slot(slime, 6);
                }
                for (int i = 0; i < (n == 1 ? 1 : 5); ++i)
                    fire.Invoke(vac, new object[] { new System.Collections.Generic.HashSet<GameObject>() });
                int remaining = GuestAmmo()[index]?.count ?? 0;
                Step("shots=" + n + " remaining=" + remaining);
                if (remaining != 6 - n) { Fail("inventory debit mismatch"); yield break; }
                Signal("fired" + n, string.Join(",", spawned().Select(a => a.ID).OrderBy(id => id)));
            }
            while (!Has("fired" + n)) yield return null;
            yield return new WaitForSecondsRealtime(1.0f);
            var active = spawned();
            string ids = string.Join(",", active.Select(a => a.ID).OrderBy(id => id));
            Step("tabbies=" + active.Length + " ids=" + ids);
            if (active.Length != n || ids != File.ReadAllText(Probe("fired" + n)) ||
                active.Any(a => a.GetComponents<NetworkActor>().Length != 1 || a.Owner != shooter))
            { Fail("shot replication mismatch"); yield break; }
            Signal("checked" + n + role);
            while (!Has("checked" + n + "host") || !Has("checked" + n + "guest") || (count == 3 && !Has("checked" + n + "third"))) yield return null;
        }
    }

    private static int shutdownTicks;

    // Force the ten-second phase tree tick into the last frame of the guest world.
    private static void ProbePhaseSites()
    {
        var director = FindObjectOfType<PhaseSiteDirector>();
        if (!director) return;
        var sites = (IEnumerable)HarmonyLib.AccessTools.Field(typeof(PhaseSiteDirector), "occupiedPhaseSites").GetValue(director);
        var treeField = HarmonyLib.AccessTools.Field(typeof(PhaseSite), "phaseableObject");
        var modelField = HarmonyLib.AccessTools.Field(typeof(SpawnResource), "model");
        int pending = 0;
        foreach (PhaseSite site in sites)
        {
            var tree = (PhaseableObject)treeField.GetValue(site);
            var spawner = tree ? tree.GetComponent<SpawnResource>() : null;
            if (spawner && !spawner.isActiveAndEnabled && modelField.GetValue(spawner) == null)
                ++pending;
        }
        HarmonyLib.AccessTools.Field(typeof(PhaseSiteDirector), "nextSpawnableResourceUpdate").SetValue(director, -1f);
        try
        {
            HarmonyLib.AccessTools.Method(typeof(PhaseSiteDirector), "Update").Invoke(director, null);
            if (pending > 0) ++shutdownTicks;
            Debug.Log("[TEST] shutdown phase tick completed, pending trees=" + pending);
        }
        catch (TargetInvocationException ex)
        {
            // Let the client finish disconnecting. The missing tick fails the test in the menu.
            Debug.LogException(ex.InnerException);
        }
    }

    private IEnumerator Start()
    {
        var args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-srmpTest");
        role = args[at + 1];
        count = int.Parse(args[at + 3]);
        folder = Path.Combine(Directory.GetParent(Environment.CurrentDirectory).FullName, "probes", args[at + 2]);
        Directory.CreateDirectory(folder);
        new HarmonyLib.Harmony("srmp.test.shutdown").Patch(
            HarmonyLib.AccessTools.Method(typeof(NetworkClient), "Shutdown"),
            postfix: new HarmonyLib.HarmonyMethod(typeof(SessionDriver), nameof(ProbePhaseSites)));
        Step("initial menu");
        Application.targetFrameRate = 30;
        while (!Menu() || Globals.UserData.UUID == Guid.Empty) yield return null;
        yield return null;
        yield return null;
        if (Globals.BeatrixController == null) { Fail("missing local animation controller"); yield break; }
        if (FindObjectOfType<SRMPConsole>() != null) { Fail("console enabled by default"); yield break; }
        Step("local animations loaded, optional console disabled");
        CheckLanguage();
        Globals.Username = role == "host" ? Host : role == "guest" ? Guest : Third;
        Step("main menu with username=" + Globals.Username);
        if (role == "host")
        {
            SRSingleton<GameContext>.Instance.AutoSaveDirector.LoadNewGame(
                "SRMP-Plus-Test", Identifiable.Id.PINK_SLIME, PlayerState.GameMode.CLASSIC,
                () => Fail("could not create ranch"));
            while (!Globals.GameLoaded) yield return null;
            while (SRSingleton<GameContext>.Instance.AutoSaveDirector.IsLoadingGame()) yield return null;
            TestStorage();
            Step("creating a room");
            MultiplayerSession.Instance.CreateLobby(false, 16500);
            while (!Globals.IsServer || string.IsNullOrEmpty(Globals.ServerCode)) yield return null;
            if (Globals.ServerCode.Length != 7) { Fail("bad code length"); yield break; }
            Signal("room", Globals.ServerCode);
            Step("hosting, waiting for peers");
        }
        else
        {
            while (!Has("room")) yield return null;
            string code = File.ReadAllText(Probe("room"));
            if (role == "third") while (!Has("guestReady")) yield return null;
            Step("joining direct");
            MultiplayerSession.Instance.JoinLobby("127.0.0.1:16500#" + code);
        }
        while (!Globals.ClientLoaded) yield return null;
        if (role == "guest") Signal("guestReady");
        while (!Synced()) yield return null;
        Step("synced actors=" + Globals.Actors.Count + " players=" + Globals.Players.Count);
        Signal("synced." + role);
        while (!Has("synced.host") || !Has("synced.guest") || (count == 3 && !Has("synced.third"))) yield return null;
        yield return new WaitForSecondsRealtime(1.0f);
        ToggleMap(true);
        yield return CheckMapNames();
        ToggleMap(false);
        var hostPosition = Globals.Players.Values.Single(p => p.Username == Host).transform.position;
        if (role == "host")
        {
            using (var stream = new BinaryWriter(File.Create(Probe("hostpos"))))
            {
                stream.Write(hostPosition.x);
                stream.Write(hostPosition.y);
                stream.Write(hostPosition.z);
            }
            Signal("posready");
        }
        else
        {
            while (!Has("posready")) yield return null;
            Vector3 expected;
            using (var stream = new BinaryReader(File.OpenRead(Probe("hostpos"))))
                expected = new Vector3(stream.ReadSingle(), stream.ReadSingle(), stream.ReadSingle());
            if (Vector3.Distance(hostPosition, expected) > 2f)
            {
                Fail("host position mismatch " + hostPosition + " vs " + expected);
                yield break;
            }
        }
        Step("host position=" + hostPosition);
        var avatar = Globals.Players.Values.Single(p => p.Username == Guest).PlayerObj.GetComponentInChildren<Animator>(true);
        if (role == "guest") avatar.speed = 0.75f;
        else while (Math.Abs(avatar.speed - 0.75f) > 0.001f) yield return null;
        Step("animation speed=" + avatar.speed);
        Signal("animated." + role);
        while (!Has("animated.host") || (count == 3 && !Has("animated.third"))) yield return null;
        if (role == "guest")
            new PacketPlayerChat { message = Message }.Send();
        while (!Saw(Guest + ": " + Message)) yield return null;
        Step("saw message from guest");
        if (role == "host")
            new PacketPlayerChat { message = Host + ": " + Reply }.Send();
        else
            while (!Saw(Host + ": " + Reply)) yield return null;
        Step("chat round trip complete");
        Signal("chat." + role);
        while (!Has("chat.host") || !Has("chat.guest") || (count == 3 && !Has("chat.third"))) yield return null;
        yield return TestNotifications();
        yield return TestShots();
        if (role == "guest")
        {
            GuestAmmo()[0] = new Ammo.Slot(Identifiable.Id.CARROT_VEGGIE, 7);
            SaveAndQuit();
            while (!Menu()) yield return null;
            Step("guest returned to menu");
            while (!Has("departed")) yield return null;
            Globals.Username = Guest;
            Step("rejoining using short code");
            MultiplayerSession.Instance.JoinLobby(File.ReadAllText(Probe("room")));
            while (!Synced()) yield return null;
            Step("synced after rejoining");
            var slot = GuestAmmo()[0];
            if (slot == null || slot.id != Identifiable.Id.CARROT_VEGGIE || slot.count != 7)
            {
                Fail("guest inventory did not survive rejoin");
                yield break;
            }
            Step("guest inventory restored, 7 carrots");
            new PacketPlayerChat { message = Rejoined }.Send();
        }
        else
        {
            while (Globals.Players.Count != count - 1) yield return null;
            Step("roster after departure=" + Globals.Players.Count);
            if (role == "host")
            {
                ToggleMap(true);
                yield return CheckMapNames();
                Signal("departed");
            }
            while (!Synced()) yield return null;
            if (role == "host")
            {
                yield return CheckMapNames();
                ToggleMap(false);
            }
        }
        while (!Saw(Guest + ": " + Rejoined)) yield return null;
        Step("chat after rejoin");
        Signal("roundtwo." + role);
        while (!Has("roundtwo.host") || !Has("roundtwo.guest") || (count == 3 && !Has("roundtwo.third"))) yield return null;
        if (role == "host")
        {
            if (count == 3)
            {
                NetworkServer.Instance.DisconnectKick(Globals.Players.Values.Single(p => p.Username == Third));
                while (!Has("done.third") || Globals.Players.Count != 2) yield return null;
                Step("kick complete, remaining players=" + Globals.Players.Count);
            }
            SaveAndQuit();
        }
        while (!Menu()) yield return null;
        yield return null;
        if (role == "third" && MultiplayerUI.Instance.kickData?.reason != PacketKickClient.Reason.Kicked)
        {
            Fail("expected explicit kick");
            yield break;
        }
        if (role != "host" && shutdownTicks != (role == "guest" ? 2 : 1))
        {
            Fail("missing phase tree update on disconnect, successful ticks=" + shutdownTicks);
            yield break;
        }
        if (Globals.Players.Count != 0) { Fail("stale players"); yield break; }
        Step("PASS room closed in menu");
        Signal("done." + role);
        finished = true;
        Application.Quit();
    }
}
