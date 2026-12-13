using System.Collections;
using System.Collections.Generic;
using SRMultiplayer;
using SRMultiplayer.Packets;
using UnityEngine;

public class ChatUI : SRSingleton<ChatUI>
{
    private const int MaxWidth = 290;
    private const string SystemPrefix = "[Система] ";
    private const float MessageSeconds = 10f;
    private const float FadeSeconds = 2f;
    private const int MaxInputLines = 5;
    private static readonly Color SystemColor = new Color(1f, 0.85f, 0.45f);

    private bool openChat;
    private string message = string.Empty;
    private readonly List<ChatMessage> messages = new List<ChatMessage>();
    private Vector2 chatScroll;
    private Vector2 overlayScroll;
    private bool scrollToLatest;
    private bool focusRequested;
    private int closedFrame = -1;

    private sealed class ChatMessage
    {
        public readonly GUIContent Content;
        public readonly bool IsSystem;
        private readonly float expiresAt = Time.unscaledTime + MessageSeconds;

        private readonly string template;
        private readonly object[] args;

        public ChatMessage(string text, bool isSystem, object[] values)
        {
            Content = new GUIContent(text);
            IsSystem = isSystem;
            template = text;
            args = values;
            Refresh();
        }

        public void Refresh()
        {
            if (!IsSystem) return;
            string body = Loc.T(template);
            if (args != null && args.Length > 0)
            {
                if (args.Length == 2 && args[1] is PediaDirector.Id id)
                    body = string.Format(body, args[0], Loc.PediaTitle(id));
                else
                    body = string.Format(body, args);
            }
            Content.text = Loc.T(SystemPrefix) + body;
        }

        public float Opacity => Mathf.Clamp01((expiresAt - Time.unscaledTime) / FadeSeconds);
    }

    private void Update()
    {
        if (!Globals.IsMultiplayer)
        {
            openChat = false;
            message = string.Empty;
            return;
        }
        if (openChat) return;

        if (closedFrame != Time.frameCount && (Input.GetKeyUp(KeyCode.Return) || Input.GetKeyUp(KeyCode.KeypadEnter)))
            StartCoroutine(FocusChat());
    }

    private void OnGUI()
    {
        if (!Globals.IsMultiplayer || (!openChat && (messages.Count == 0 || messages[messages.Count - 1].Opacity <= 0f)))
            return;

        var box = RussianChatFont.GetBox(GUI.skin);
        var area = new Rect(20, Screen.height / 2, MaxWidth + 10, 300);
        GUILayout.BeginArea(area, openChat ? box : GUIStyle.none);
        DrawHistory(box);
        if (openChat)
            DrawInput(area.width - box.padding.horizontal);
        GUILayout.EndArea();
    }

    private void DrawHistory(GUIStyle box)
    {
        var scroll = GUILayout.BeginScrollView(openChat ? chatScroll : overlayScroll);
        var originalColor = GUI.color;
        foreach (var msg in messages)
        {
            if (!openChat && msg.Opacity <= 0f) continue;
            var color = msg.IsSystem ? originalColor * SystemColor : originalColor;
            if (!openChat) color.a *= msg.Opacity;
            GUI.color = color;
            GUILayout.Label(msg.Content, box, GUILayout.MaxWidth(MaxWidth));
        }
        GUI.color = originalColor;
        if (openChat && scrollToLatest && Event.current.type == EventType.Repaint)
        {
            if (messages.Count > 0)
                GUI.ScrollTo(new Rect(0, GUILayoutUtility.GetLastRect().yMax - 1, 1, 1));
            scrollToLatest = false;
        }
        GUILayout.EndScrollView();
        if (openChat) chatScroll = scroll;
        else overlayScroll = scroll;
    }

    private static bool IsEnter(Event e)
    {
        return e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter ||
               e.character == '\n' || e.character == '\r';
    }

    private void DrawInput(float innerWidth)
    {
        var e = Event.current;
        // A text area normally inserts a newline before the key-up that sends chat.
        if (e.type == EventType.KeyDown && IsEnter(e))
            e.Use();

        var input = RussianChatFont.GetInput(GUI.skin);
        float width = innerWidth - input.margin.horizontal;
        float height = InputHeight(input, message, width);
        GUI.SetNextControlName("ChatInput");
        message = GUILayout.TextArea(message, input, GUILayout.Width(width), GUILayout.Height(height));
        if (focusRequested && e.type == EventType.Repaint)
        {
            GUI.FocusControl("ChatInput");
            focusRequested = false;
        }
        if (e.rawType == EventType.KeyUp && IsEnter(e))
        {
            openChat = false;
            closedFrame = Time.frameCount;
            GUI.FocusControl(null);
            if (!string.IsNullOrWhiteSpace(message))
            {
                string text = Globals.IsServer ? Globals.Username + ": " + message : message;
                if (Globals.IsServer) AddChatMessage(text);
                new PacketPlayerChat { message = text }.Send();
            }
            message = string.Empty;
        }
    }

    private static float InputHeight(GUIStyle input, string text, float width)
    {
        float line = input.lineHeight;
        float padding = input.padding.vertical;
        return Mathf.Ceil(Mathf.Clamp(input.CalcHeight(new GUIContent(text), width),
            line + padding, MaxInputLines * line + padding));
    }

    public void AddChatMessage(string text)
    {
        if (text.StartsWith(SystemPrefix, System.StringComparison.Ordinal))
            AddSystemMessage(text.Substring(SystemPrefix.Length));
        else
            AddMessage(text, false, null);
    }

    internal void RefreshLanguage()
    {
        foreach (var item in messages) item.Refresh();
    }

    internal void PlayerJoined(string username) => AddSystemMessage("{0} зашёл в игру.", username);
    internal void PlayerLeft(string username) => AddSystemMessage("{0} вышел из игры.", username);

    internal void AddSystemMessage(string text, params object[] args) => AddMessage(text, true, args);

    internal void Discovery(string username, PediaDirector.Id id) =>
        AddSystemMessage("{0} открыл запись «{1}» в Слаймопедии.", username, id);

    internal void BroadcastDiscovery(string username, PediaDirector.Id id, string title)
    {
        Discovery(username, id);
        // Keep the readable fallback first for clients predating localized notifications.
        new PacketPlayerChat
        {
            message = SystemPrefix + $"{username} открыл запись «{title}» в Слаймопедии.",
            DiscoveryId = id,
            Discoverer = username
        }.SendToAll(Lidgren.Network.NetDeliveryMethod.ReliableOrdered);
    }

    private void AddMessage(string text, bool isSystem, object[] args)
    {
        messages.Add(new ChatMessage(text, isSystem, args));
        overlayScroll = new Vector2(0, 100000);
        if (openChat) scrollToLatest = true;
    }

    public void Clear()
    {
        messages.Clear();
        chatScroll = Vector2.zero;
        overlayScroll = Vector2.zero;
        scrollToLatest = false;
        focusRequested = false;
        openChat = false;
        message = string.Empty;
    }

    private IEnumerator FocusChat()
    {
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();
        if (!Globals.IsMultiplayer)
            yield break;
        openChat = true;
        focusRequested = true;
        scrollToLatest = true;
    }
}
