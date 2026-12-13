using System;
using System.Linq;
using System.Net.Sockets;
using SRMultiplayer.Packets;
using SRMultiplayer.PlusNet;
using UnityEngine.SceneManagement;

namespace SRMultiplayer.Networking
{
    public sealed class MultiplayerSession : SRSingleton<MultiplayerSession>
    {
        private ITransport transport;
        private RoomLink room;
        private NetworkClient client;
        private NetworkServer server;
        private bool closing;
        public string ServerCode { get; private set; } = "";
        public bool Connecting => client != null && !Globals.IsClient;
        public bool UsingSteam => transport is SteamTransport;
        public static bool SteamAvailable => SteamTransport.Available;
        public string[] DirectInvites => (transport as DirectTransport)?.DirectInvites ?? Array.Empty<string>();
        public bool DiscoveryAvailable => (transport as DirectTransport)?.DiscoveryAvailable ?? false;

        public static bool ValidName(string name) =>
            !string.IsNullOrWhiteSpace(name) && name.Length <= 30 && name == name.Trim() &&
            name.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == ' ');

        private static void Error(string message)
        {
            var menu = MultiplayerUI.Instance;
            if (menu != null)
                menu.kickData = new PacketKickClient { reason = PacketKickClient.Reason.Custom, data = message };
        }

        private bool CanStart()
        {
            if (transport != null || closing || Globals.BeatrixController == null) return false;
            if (MultiplayerUI.Instance != null) MultiplayerUI.Instance.kickData = null;
            if (!ValidName(Globals.Username)) { Error("Укажите ник в меню SRMP+."); return false; }
            if (Globals.UserData.UUID == Guid.Empty)
            {
                Error("Отсутствует идентификатор игрока. Проверьте файл SRMP/userdata.json.");
                return false;
            }
            return true;
        }

        public void CreateLobby(bool useSteam, int port)
        {
            if (!Globals.GameLoaded || !CanStart()) return;
            try
            {
                var key = RoomLink.GenerateCode();
                if (useSteam)
                {
                    var steam = new SteamTransport();
                    transport = steam;
                    ServerCode = steam.Host(key);
                }
                else
                {
                    var direct = new DirectTransport();
                    transport = direct;
                    direct.Host(key, port);
                    ServerCode = key;
                }
                room = new RoomLink(transport, true, key);
                server = new NetworkServer(room);
                server.StartListen();
                SRMP.Log(useSteam ? "Steam room ready." : $"Direct room ready on TCP {port}.");
            }
            catch (Exception e)
            {
                SRMP.Log("Room creation failed: " + e);
                Error(e is SocketException ? "Не удалось открыть TCP-порт. Выберите другой порт." : e.Message);
                Close(false, true);
            }
        }

        public void JoinLobby(string code)
        {
            if (Globals.GameLoaded || !CanStart()) return;
            try
            {
                code = (code ?? "").Trim().ToUpperInvariant();
                string key;
                if (code.StartsWith("S-", StringComparison.Ordinal))
                {
                    var steam = new SteamTransport();
                    transport = steam;
                    key = steam.Join(code);
                }
                else
                {
                    var direct = new DirectTransport();
                    transport = direct;
                    key = direct.Join(code);
                }
                ServerCode = code;
                room = new RoomLink(transport, false, key);
                client = new NetworkClient(room);
            }
            catch (Exception e)
            {
                SRMP.Log("Join failed: " + e.Message);
                Error(e.Message);
                CloseSession();
            }
        }

        private void Update()
        {
            if (room == null || closing) return;
            try
            {
                if (Connecting && Globals.GameLoaded) { CloseSession(); return; }
                room.Poll();
                client?.CheckTimeout();
                server?.CheckTimeout();
            }
            catch (Exception e)
            {
                SRMP.Log("Session error: " + e);
                Error("Ошибка соединения. Подробности в SRMP/Logs.");
                CloseSession(returnToMenu: true);
            }
        }

        private void OnApplicationQuit() => CloseSession();
        public override void OnDestroy()
        {
            CloseSession();
            base.OnDestroy();
        }

        internal void CloseAfterSave() => Close(false, true);
        public void CloseSession(bool returnToMenu = false) => Close(returnToMenu, false);

        private void Close(bool returnToMenu, bool saved)
        {
            if (closing || transport == null) return;
            closing = true;
            bool joined = Globals.IsClient;
            bool hosting = Globals.IsServer;
            try
            {
                // Capture guest inventory or host world while the network role is still known.
                if (!saved && (joined || hosting)) Patches.MultiplayerSave.Checkpoint("session closing");
                server?.AnnounceShutdown();
            }
            catch (Exception e) { SRMP.Log("Session closure: " + e); }
            finally
            {
                client?.Shutdown();
                server?.Shutdown();
                try
                {
                    if (room != null) room.Dispose();
                    else transport.Dispose();
                }
                catch (Exception e) { SRMP.Log("Transport closure: " + e); }
                room = null;
                transport = null;
                server = null;
                client = null;
                ServerCode = "";
                closing = false;
                if (returnToMenu && (joined || hosting)) SceneManager.LoadScene(2);
            }
        }
    }
}
