using System;
using System.Collections.Generic;
using System.IO;
using Lidgren.Network;
using SRMultiplayer.Enums;
using SRMultiplayer.Packets;
using SRMultiplayer.PlusNet;
using UnityEngine;

namespace SRMultiplayer.Networking
{
    public sealed class NetworkClient
    {
        private readonly RoomLink room;
        private int host;
        private float deadline;
        public static NetworkClient Instance { get; private set; }
        public NetworkClientStatus Status { get; private set; }

        internal NetworkClient(RoomLink room)
        {
            this.room = room;
            Instance = this;
            Status = NetworkClientStatus.Connecting;
            deadline = Time.realtimeSinceStartup + 35;
            room.Connected += Authenticate;
            room.Received += Receive;
            room.Disconnected += (id, reason) => HostLost(reason);
        }

        private void Authenticate(int id)
        {
            host = id;
            Status = NetworkClientStatus.Authenticating;
            var message = new NetOutgoingMessage();
            message.Write((ushort)PacketType.Authentication);
            message.Write(Globals.Version);
            message.Write(Globals.Username);
            message.Write(Globals.UserData.UUID.ToByteArray());
            var mods = Globals.Mods;
            message.Write(mods.Count);
            foreach (var mod in mods) message.Write(mod);
            room.Send(id, GameProtocol.Finish(message));
        }

        public void SendPacket(IPacket packet, NetDeliveryMethod delivery = NetDeliveryMethod.ReliableOrdered)
        {
            if (Status == NetworkClientStatus.Connected)
                room.Send(host, GameProtocol.Serialize(packet), GameProtocol.Reliable(packet, delivery));
        }

        private void Receive(int id, byte[] data)
        {
            if (id != host || Status == NetworkClientStatus.Disconnected) return;
            try
            {
                var message = GameProtocol.Read(data, out var type);
                if (type == PacketType.Authentication)
                {
                    if (Status == NetworkClientStatus.Authenticating) LoadRoster(message);
                    return;
                }
                if (type == PacketType.KickPlayer || Status == NetworkClientStatus.Connected &&
                    (Globals.GameLoaded || type == PacketType.PlayerJoined || type == PacketType.PlayerLeft ||
                    type == PacketType.PlayerLoaded || type == PacketType.PlayerChat))
                    NetworkHandlerClient.HandlePacket(type, message);
            }
            catch (Exception e)
            {
                SRMP.Log("Client receive: " + e);
                if (!Globals.ClientLoaded) HostLost("Ошибка синхронизации мира. Проверьте версии игры и модов.");
            }
        }

        private void LoadRoster(NetIncomingMessage message)
        {
            var local = message.ReadByte();
            int count = message.ReadInt32();
            if (count < 2 || count > RoomLink.MaxGuests + 1 || local < 2)
                throw new InvalidDataException("Invalid player count or local ID.");
            var names = new Dictionary<byte, string>();
            var loaded = new HashSet<byte>();
            for (int i = 0; i < count; i++)
            {
                byte id = message.ReadByte();
                string name = message.ReadString();
                if (id == 0 || !MultiplayerSession.ValidName(name)) throw new InvalidDataException("Invalid roster.");
                names.Add(id, name);
                if (message.ReadBoolean()) loaded.Add(id);
            }
            var party = new Guid(message.ReadBytes(16));
            var mode = (PlayerState.GameMode)message.ReadByte();
            var world = message.ReadString();
            if (!names.ContainsKey(1) || !names.ContainsKey(local) || names[local] != Globals.Username ||
                !PlayerSaveFile.IsWorldFileName(world) || !Enum.IsDefined(typeof(PlayerState.GameMode), mode))
                throw new InvalidDataException("Invalid world.");
            Globals.LocalID = local;
            Globals.PartyID = party;
            Globals.CurrentGameName = world;
            Status = NetworkClientStatus.Connected;
            deadline = Time.realtimeSinceStartup + 120;
            foreach (var entry in names)
            {
                var obj = new GameObject($"{entry.Value} ({entry.Key})");
                UnityEngine.Object.DontDestroyOnLoad(obj);
                var player = obj.AddComponent<NetworkPlayer>();
                player.ID = entry.Key;
                player.Username = entry.Value;
                player.HasLoaded = loaded.Contains(entry.Key);
                player.State = NetworkPlayerState.Connected;
                Globals.Players.Add(entry.Key, player);
                if (entry.Key == local) Globals.LocalPlayer = player;
            }
            SRMP.Log("Authenticated. Loading shared world.");
            SRSingleton<GameContext>.Instance.AutoSaveDirector.LoadNewGame(
                "SRMultiplayerGame", Identifiable.Id.GOLD_SLIME, mode,
                () => { if (Instance == this) HostLost("Не удалось загрузить мир."); });
        }

        internal void Shutdown()
        {
            Status = NetworkClientStatus.Disconnected;
            if (Instance == this) Instance = null;
            Globals.ClientLoaded = false;
        }

        internal void CheckTimeout()
        {
            if (!Globals.ClientLoaded && Time.realtimeSinceStartup >= deadline)
                HostLost("Хост не отвечает. Проверьте приглашение и сеть.");
        }

        internal void HostLost(string message)
        {
            if (Instance != this) return;
            var menu = MultiplayerUI.Instance;
            if (menu != null && menu.kickData == null)
                menu.kickData = new PacketKickClient { reason = PacketKickClient.Reason.Custom, data = message };
            MultiplayerSession.Instance.CloseSession(returnToMenu: true);
        }
    }
}
