using System;
using SRMultiplayer;
using SRMultiplayer.Networking;
using SRMultiplayer.Packets;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MultiplayerUI : SRSingleton<MultiplayerUI>
{
    private const int DefaultPort = 16500;
    private const int InviteLimit = 128;
    private Rect window;
    private Vector2 scroll;
    private int mode;
    private bool editingName;
    private bool help;
    private string nameDraft;
    private string invite = "";
    private string port;
    private string copied;
    private float copiedUntil;
    private bool steamAvailable;
    private bool preferSteam = true;
    private float checkSteamAt;
    private NetworkPlayer confirmKick;
    private Action pending;
    public PacketKickClient kickData;
    private PacketKickClient shownError;
    private GUISkin skin;
    private GUIStyle windowStyle, label, heading, hint, warning, button, input, primary;

    public override void Awake()
    {
        base.Awake();
        Loc.Initialize();
        mode = Mathf.Clamp(PlayerPrefs.GetInt("SRMP_Menu", 2), 0, 2);
        nameDraft = Globals.Username = PlayerPrefs.GetString("SRMP_Username", "").Trim();
        port = PlayerPrefs.GetString("SRMP_Port", DefaultPort.ToString());
        if (!ValidPort(out _)) port = DefaultPort.ToString();
        window = new Rect(Screen.width - 372, 16, 356, 0);
    }

    private bool ValidPort(out int number) =>
        int.TryParse(port, out number) && number >= 1 && number <= 65535;

    private bool Submit(string title, bool enabled)
    {
        bool previous = GUI.enabled;
        try
        {
            GUI.enabled = previous && enabled;
            return GUILayout.Button(title, primary);
        }
        finally { GUI.enabled = previous; }
    }

    private void SetMode(int next)
    {
        mode = next;
        PlayerPrefs.SetInt("SRMP_Menu", mode);
    }

    private void Update()
    {
        // Network and scene changes must happen outside the IMGUI layout/repaint pass.
        Loc.FollowGame();
        var action = pending;
        pending = null;
        if (action != null)
        {
            scroll = Vector2.zero;
            try { action(); }
            catch (Exception ex)
            {
                SRMP.Log("Multiplayer menu: " + ex);
                kickData = new PacketKickClient { reason = PacketKickClient.Reason.Custom, data = ex.Message };
            }
        }
        if (shownError != kickData)
        {
            shownError = kickData;
            scroll = Vector2.zero;
            if (kickData != null) mode = 2;
        }
        if (Input.GetKeyDown(KeyCode.F4)) SetMode(mode == 2 ? 0 : 2);
        if (Input.GetKeyDown(KeyCode.F3)) SetMode(mode == 2 ? 1 : 2);

        if (!Globals.GameLoaded || Globals.IsMultiplayer || Globals.PauseState != PauseState.Pause)
        {
            checkSteamAt = 0;
            return;
        }
        if (Time.unscaledTime >= checkSteamAt)
        {
            checkSteamAt = Time.unscaledTime + 3;
            steamAvailable = MultiplayerSession.SteamAvailable;
        }
    }

    private void PrepareStyles()
    {
        if (skin == GUI.skin && windowStyle != null) return;
        skin = GUI.skin;
        var font = RussianChatFont.GetInput(skin).font;
        windowStyle = new GUIStyle(skin.window) { font = font, fontSize = 14, richText = false };
        label = new GUIStyle(skin.label)
        {
            font = font,
            fontSize = 14,
            richText = false,
            wordWrap = true,
            alignment = TextAnchor.MiddleLeft
        };
        heading = new GUIStyle(label) { fontSize = 16, fontStyle = FontStyle.Bold };
        heading.normal.textColor = new Color(1f, 0.87f, 0.53f);
        hint = new GUIStyle(label) { fontSize = 13 };
        hint.normal.textColor = new Color(0.82f, 0.88f, 0.93f);
        warning = new GUIStyle(label);
        warning.normal.textColor = new Color(1f, 0.7f, 0.55f);
        input = new GUIStyle(skin.textField)
        {
            font = font,
            fontSize = 14,
            richText = false,
            wordWrap = false,
            alignment = TextAnchor.MiddleLeft,
            fixedHeight = 28,
            stretchWidth = true
        };
        button = new GUIStyle(skin.button) { font = font, fontSize = 14, richText = false, fixedHeight = 26 };
        primary = new GUIStyle(button) { fontStyle = FontStyle.Bold, fixedHeight = 32 };
        primary.normal.textColor = heading.normal.textColor;
    }

    private void OnGUI()
    {
        if (SceneManager.GetActiveScene().buildIndex < 2 || MultiplayerSession.Instance == null) return;
        if (Globals.GameLoaded && SRSingleton<Map>.Instance != null && SRSingleton<Map>.Instance.mapUI.gameObject.activeInHierarchy) return;
        if (Globals.IsMultiplayer ? Globals.PauseState != PauseState.Pause :
            !Levels.isMainMenu() && (!Globals.GameLoaded || Globals.PauseState != PauseState.Pause)) return;

        PrepareStyles();
        float width = Mathf.Min(356, Screen.width - 16);
        float height = mode == 0 ? 56 : mode == 1 ? 138 :
            Globals.IsMultiplayer ? 408 : kickData != null || help ? 340 :
            MultiplayerSession.Instance.Connecting ? 178 :
            editingName || !MultiplayerSession.ValidName(Globals.Username) ? 212 : 302;
        if (mode == 2) height += 36;
        height = Mathf.Min(height, Screen.height - 16);
        window.x = Mathf.Clamp(window.x, 8, Screen.width - width - 8);
        window.y = Mathf.Clamp(window.y, 8, Screen.height - height - 8);
        window.width = width;
        window.height = height;
        window = GUILayout.Window(GetInstanceID(), window, DrawWindow, "SRMP+ " + Globals.DisplayVersion,
            windowStyle, GUILayout.Width(width), GUILayout.Height(height));
    }

    private void DrawWindow(int id)
    {
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(mode == 1 ? Loc.T("F3  Развернуть") : Loc.T("F3  Кратко"), button))
            pending = () => SetMode(mode == 1 ? 2 : 1);
        if (GUILayout.Button(mode == 0 ? Loc.T("F4  Развернуть") : Loc.T("F4  Свернуть"), button))
            pending = () => SetMode(mode == 0 ? 2 : 0);
        GUILayout.EndHorizontal();

        if (mode == 2)
        {
            GUILayout.BeginHorizontal();
            LanguageButton("auto", Loc.T("Как в игре"));
            LanguageButton("ru", "Русский");
            LanguageButton("en", "English");
            GUILayout.EndHorizontal();
        }
        if (mode != 0)
        {
            scroll = GUILayout.BeginScrollView(scroll, false, false, GUIStyle.none, skin.verticalScrollbar);
            var session = MultiplayerSession.Instance;
            if (Globals.BeatrixController == null)
                GUILayout.Label(Loc.T("Не найдены анимации. Закройте игру и повторно запустите установщик SRMP+."), warning);
            else if (kickData != null) DrawError();
            else if (session.Connecting)
            {
                GUILayout.Label(Loc.T("Подключаемся к хосту…"), heading);
                if (GUILayout.Button(Loc.T("Отменить"), button))
                    pending = () => { if (session.Connecting) session.CloseSession(); };
            }
            else if (mode == 1) DrawSummary(session);
            else if (Globals.IsMultiplayer) DrawRoom(session);
            else if (editingName || !MultiplayerSession.ValidName(Globals.Username)) DrawName();
            else if (help) DrawHelp();
            else
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(Globals.Username, label);
                if (GUILayout.Button(Loc.T("Сменить ник"), button, GUILayout.Width(112)))
                    pending = () => { nameDraft = Globals.Username; editingName = true; };
                GUILayout.EndHorizontal();
                GUILayout.Space(6);
                if (Levels.isMainMenu()) DrawJoin(session);
                else DrawHost(session);
            }
            GUILayout.EndScrollView();
        }
        GUI.DragWindow(new Rect(0, 0, window.width, 20));
    }

    private void LanguageButton(string code, string caption)
    {
        if (GUILayout.Button(caption, Loc.Preference == code ? primary : button, GUILayout.Width(102)))
            pending = () => Loc.Select(code);
    }

    private void DrawSummary(MultiplayerSession session)
    {
        if (!MultiplayerSession.ValidName(Globals.Username))
        {
            if (GUILayout.Button(Loc.T("Выбрать ник"), button)) pending = () => SetMode(2);
            return;
        }
        string role = Globals.IsServer ? Loc.T("Хост") : Globals.IsClient ? Loc.T("Гость") : Loc.T("Ник");
        GUILayout.Label(role + " · " + Globals.Username, label);
        if (Globals.IsServer) DrawCopy(Globals.ServerCode);
        else if (!Globals.IsMultiplayer && !Levels.isMainMenu())
        {
            bool steam = preferSteam && steamAvailable;
            if (GUILayout.Button(steam ? Loc.T("Открыть через Steam") : Loc.T("Открыть по TCP"), button))
                StartHosting(session, steam);
        }
    }

    private void DrawName()
    {
        GUILayout.Label(Loc.T("Ник в игре"), heading);
        nameDraft = GUILayout.TextField(nameDraft, 30, input, GUILayout.Width(window.width - 44));
        string name = nameDraft.Trim();
        bool valid = MultiplayerSession.ValidName(name);
        GUILayout.Label(Loc.T("До 30 знаков. Буквы, цифры, пробел, дефис и подчёркивание."), valid ? hint : warning);
        GUILayout.BeginHorizontal();
        if (Submit(Loc.T("Сохранить"), valid))
            pending = () =>
            {
                Globals.Username = name;
                PlayerPrefs.SetString("SRMP_Username", name);
                PlayerPrefs.Save();
                editingName = false;
            };
        if (MultiplayerSession.ValidName(Globals.Username) && GUILayout.Button(Loc.T("Отмена"), button))
            pending = () => editingName = false;
        GUILayout.EndHorizontal();
    }

    private void DrawJoin(MultiplayerSession session)
    {
        GUILayout.Label(Loc.T("Войти в игру"), heading);
        GUILayout.Label(Loc.T("Код Steam, 7 знаков в локальной сети или адрес вида IP:порт#код"), hint);
        GUILayout.BeginHorizontal();
        invite = GUILayout.TextField(invite, InviteLimit, input, GUILayout.Width(window.width - 134));
        if (GUILayout.Button(Loc.T("Вставить"), button, GUILayout.Width(86)))
        {
            var text = (GUIUtility.systemCopyBuffer ?? "").Trim();
            if (text.Length <= InviteLimit) invite = text;
            GUI.FocusControl(null);
        }
        GUILayout.EndHorizontal();
        if (Submit(Loc.T("Подключиться"), !string.IsNullOrWhiteSpace(invite)))
            pending = () => session.JoinLobby(invite.Trim());
        if (GUILayout.Button(Loc.T("Как пригласить друзей?"), button)) pending = () => help = true;
    }

    private void DrawHost(MultiplayerSession session)
    {
        GUILayout.Label(Loc.T("Открыть ферму для друзей"), heading);
        bool steam = steamAvailable && preferSteam;
        if (steamAvailable)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Steam", steam ? primary : button)) pending = () => preferSteam = true;
            if (GUILayout.Button(Loc.T("Напрямую"), steam ? button : primary)) pending = () => preferSteam = false;
            GUILayout.EndHorizontal();
        }
        if (steam)
            GUILayout.Label(Loc.T("Гости должны быть в вашем списке друзей Steam."), hint);
        else
        {
            GUILayout.Label(steamAvailable ? Loc.T("Локальная сеть, VPN или доступный IP.") :
                Loc.T("Steam недоступен. Можно играть по локальной сети, через VPN или по IP."), hint);
            GUILayout.BeginHorizontal();
            GUILayout.Label(Loc.T("Порт TCP"), label);
            port = GUILayout.TextField(port, 5, input, GUILayout.Width(88));
            GUILayout.EndHorizontal();
        }
        bool valid = steam || ValidPort(out _);
        if (Submit(valid ? Loc.T("Открыть игру") : Loc.T("Введите порт от 1 до 65535"), valid))
            StartHosting(session, steam);
    }

    private void StartHosting(MultiplayerSession session, bool steam)
    {
        bool valid = ValidPort(out int number);
        if (!steam && !valid)
        {
            pending = () => SetMode(2);
            return;
        }
        pending = () =>
        {
            if (!Globals.GameLoaded || Globals.IsMultiplayer) return;
            if (!steam)
            {
                port = number.ToString();
                PlayerPrefs.SetString("SRMP_Port", port);
                PlayerPrefs.Save();
            }
            session.CreateLobby(steam, valid ? number : DefaultPort);
        };
    }

    private void DrawCopy(string text)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(text, label);
        bool done = copied == text && Time.unscaledTime < copiedUntil;
        if (GUILayout.Button(done ? Loc.T("Скопировано") : Loc.T("Копировать"), button, GUILayout.Width(112)))
        {
            GUIUtility.systemCopyBuffer = text;
            copied = text;
            copiedUntil = Time.unscaledTime + 2;
        }
        GUILayout.EndHorizontal();
    }

    private void DrawRoom(MultiplayerSession session)
    {
        if (Globals.IsServer)
        {
            GUILayout.Label(session.UsingSteam ? Loc.T("Код Steam") : Loc.T("Код локальной сети"), heading);
            DrawCopy(Globals.ServerCode);
            if (!session.UsingSteam)
            {
                if (!session.DiscoveryAvailable)
                    GUILayout.Label(Loc.T("Автопоиск недоступен. Передайте полный адрес с кодом."), warning);
                GUILayout.Label(Loc.T("Приглашения по IP"), heading);
                var addresses = session.DirectInvites;
                if (addresses.Length == 0)
                    GUILayout.Label(string.Format(Loc.T("Отправьте свой IP в формате IP:{0}#{1}"), port, Globals.ServerCode), hint);
                else
                {
                    GUILayout.Label(Loc.T("Выберите адрес сети, общей с гостем."), hint);
                    foreach (string address in addresses) DrawCopy(address);
                }
            }
        }
        else GUILayout.Label(Loc.T("Вы в гостях · ") + (session.UsingSteam ? "Steam" : "TCP"), heading);

        GUILayout.Space(8);
        GUILayout.Label(Loc.T("Игроки  ") + Globals.Players.Count + " / 16", heading);
        foreach (var member in Globals.Players.Values)
        {
            if (member == null || string.IsNullOrEmpty(member.Username)) continue;
            GUILayout.BeginHorizontal();
            string role = member.ID == 1 ? Loc.T(" · хост") : "";
            GUILayout.Label(member.Username + role + (member.IsLocal ? Loc.T(" · вы") : ""), label);
            if (Globals.IsServer && !member.IsLocal)
            {
                if (confirmKick == member)
                {
                    if (GUILayout.Button(Loc.T("Да"), button, GUILayout.Width(48)))
                        pending = () =>
                        {
                            confirmKick = null;
                            if (Globals.IsServer && member != null &&
                                Globals.Players.TryGetValue(member.ID, out var current) && current == member)
                                NetworkServer.Instance.DisconnectKick(member);
                        };
                    if (GUILayout.Button(Loc.T("Нет"), button, GUILayout.Width(48))) pending = () => confirmKick = null;
                }
                else if (GUILayout.Button(Loc.T("Исключить"), button, GUILayout.Width(106)))
                    pending = () => confirmKick = member;
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.Label(Loc.T("Чтобы завершить сеанс, выберите «Сохранить и выйти» в меню игры."), hint);
    }

    private void DrawHelp()
    {
        GUILayout.Label(Loc.T("Как стать хостом"), heading);
        GUILayout.Label(Loc.T("1. Создайте ферму или загрузите сохранение. Откройте меню паузы."), label);
        GUILayout.Label(Loc.T("2. В панели SRMP+ выберите способ связи и нажмите «Открыть игру»."), label);
        GUILayout.Label(Loc.T("3. Отправьте друзьям код Steam или код локальной сети. Для VPN и прямого подключения скопируйте адрес целиком вместе с кодом."), label);
        GUILayout.Label(Loc.T("Сверьте версию SRMP+ и моды. В Steam добавьте друг друга в друзья. Отправляйте код только тем, кому доверяете."), hint);
        GUILayout.Space(8);
        GUILayout.Label("SRMP+ © 2026 Hikerys · SRMP © 2021 Saty", hint);
        GUILayout.Label(Loc.T("Неофициальный форк. Распространяется по GNU GPL v3 без гарантий. См. LICENSE.txt и CREDITS.md."), hint);
        if (GUILayout.Button(Loc.T("Назад"), button)) pending = () => help = false;
    }

    private void DrawError()
    {
        GUILayout.Label(Loc.T("Сетевая игра"), heading);
        string message;
        switch (kickData.reason)
        {
            case PacketKickClient.Reason.Kicked:
                message = Loc.T("Хост исключил вас из игры.");
                break;
            case PacketKickClient.Reason.VersionMismatch:
                var version = (int)kickData.data;
                message = string.Format(Loc.T("Разные версии SRMP+. У вас {0}, у хоста {1}."), Globals.DisplayVersion, Globals.FormatVersion(version));
                break;
            case PacketKickClient.Reason.ModsMismatch:
                message = Loc.T("Различается набор модов. Проверьте ") + kickData.data;
                break;
            case PacketKickClient.Reason.DLCMismatch:
                message = Loc.T("Различается набор дополнений. Проверьте ") + kickData.data;
                break;
            default:
                message = Loc.Error(kickData.data as string);
                break;
        }
        GUILayout.Label(message, warning);
        if (GUILayout.Button(Loc.T("Понятно"), button)) pending = () => kickData = null;
    }
}
