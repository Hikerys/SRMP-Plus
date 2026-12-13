using Lidgren.Network;
using SRMultiplayer.Packets;
using SRMultiplayer.PlusNet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SRMultiplayer.Networking
{
    public sealed class NetworkServer
    {
        public enum ServerStatus { Stopped, Running }
        public ServerStatus status { get; private set; }
        public static NetworkServer Instance { get; private set; }
        internal readonly PediaDiscoveries Discoveries = new PediaDiscoveries();
        private readonly RoomLink room;
        private readonly Dictionary<int, float> deadlines = new Dictionary<int, float>();
        private readonly Dictionary<int, byte> playerIds = new Dictionary<int, byte>();
        private readonly Dictionary<byte, int> peers = new Dictionary<byte, int>();
        private int nextId = 2;

        internal NetworkServer(RoomLink room)
        {
            this.room = room;
            Instance = this;
            room.Connected += id => deadlines[id] = Time.realtimeSinceStartup + 15;
            room.Received += Receive;
            room.Disconnected += (id, reason) =>
            {
                if (id == 0) throw new IOException(reason);
                RemoveGuest(id);
            };
        }

        internal void StartListen()
        {
            Directory.CreateDirectory(Path.Combine(SRMP.ModDataPath, SRSingleton<GameContext>.Instance.AutoSaveDirector.SavedGame.GetName()));
            status = ServerStatus.Running;
            Globals.PartyID = Guid.NewGuid();
            Globals.LocalID = 1;
            Globals.LocalPlayer = SRSingleton<SceneContext>.Instance.Player.AddComponent<NetworkPlayer>();
            Globals.LocalPlayer.ID = Globals.LocalID;
            Globals.LocalPlayer.Username = Globals.Username;
            Globals.LocalPlayer.HasLoaded = true;
            Globals.LocalPlayer.State = NetworkPlayerState.Connected;
            Globals.LocalPlayer.Spawn();
            Globals.Players.Add(Globals.LocalID, Globals.LocalPlayer);
            Globals.ClientLoaded = true;
            foreach (var netRegion in Globals.Regions.Values)
            {
                if (netRegion.Region.root.activeInHierarchy)
                {
                    netRegion.AddPlayer(Globals.LocalPlayer);
                    netRegion.TakeOwnership();
                }
            }
            foreach (var actor in SRSingleton<SceneContext>.Instance.GameModel.AllActors().Values)
            {
                if (actor.ident != Identifiable.Id.NONE && actor.ident != Identifiable.Id.PLAYER && !Identifiable.SCENE_OBJECTS.Contains(actor.ident))
                {
                    var netActor = actor.transform.gameObject.AddComponent<NetworkActor>();
                    netActor.ID = Utils.GetRandomActorID();
                    netActor.Ident = (ushort)actor.ident;
                    netActor.RegionSet = (byte)actor.currRegionSetId;
                    if (actor.transform.gameObject.activeInHierarchy)
                    {
                        netActor.Owner = Globals.LocalID;
                    }

                    Globals.Actors.Add(netActor.ID, netActor);
                }
            }
            foreach (var landPlot in SRSingleton<SceneContext>.Instance.GameModel.AllLandPlots().Values)
            {
                var netLandPlot = landPlot.gameObj.GetComponent<NetworkLandplot>();
                netLandPlot.Plot = landPlot.gameObj.GetComponentInChildren<LandPlot>(true);
            }
            foreach (TutorialDirector.Id tut in (TutorialDirector.Id[])Enum.GetValues(typeof(TutorialDirector.Id)))
            {
                SRSingleton<SceneContext>.Instance.TutorialDirector.tutModel.completedIds.Add(tut);
            }
            ChatUI.Instance.AddSystemMessage("Вы открыли игру для друзей.");
        }

        public void SendPacket(byte target, IPacket packet, NetDeliveryMethod delivery = NetDeliveryMethod.ReliableOrdered)
        {
            if (peers.TryGetValue(target, out int peer))
                room.Send(peer, GameProtocol.Serialize(packet), GameProtocol.Reliable(packet, delivery));
        }

        public void SendPacketToAll(IPacket packet, byte? except = null, NetDeliveryMethod delivery = NetDeliveryMethod.ReliableOrdered)
        {
            byte[] data = null;
            foreach (var entry in peers)
            {
                if (entry.Key == except) continue;
                if (data == null) data = GameProtocol.Serialize(packet);
                room.Send(entry.Value, data, GameProtocol.Reliable(packet, delivery));
            }
        }

        private void Receive(int peer, byte[] data)
        {
            if (status != ServerStatus.Running) return;
            PacketType type = PacketType.Unknown;
            try
            {
                var message = GameProtocol.Read(data, out type);
                if (!playerIds.TryGetValue(peer, out byte id))
                {
                    if (type != PacketType.Authentication || data.Length > 65536 || !deadlines.ContainsKey(peer))
                        throw new InvalidDataException("Invalid authentication message.");
                    Authenticate(peer, message);
                    return;
                }
                var player = Globals.Players[id];
                if (type == PacketType.Authentication || (type == PacketType.PlayerLoaded && player.HasLoaded)) return;
                if (!player.HasLoaded && type != PacketType.PlayerLoaded &&
                    type != PacketType.RegionChange && type != PacketType.RegionOwner) return;
                NetworkHandlerServer.HandlePacket(type, message, player);
                if (player.HasLoaded) deadlines.Remove(peer);
            }
            catch (Exception e)
            {
                SRMP.Log($"Server receive {type}: {e}");
                if (!playerIds.ContainsKey(peer) || type == PacketType.PlayerLoaded)
                    Reject(peer, "Не удалось синхронизировать данные игрока.");
            }
        }

        private void Authenticate(int peer, NetIncomingMessage message)
        {
            if (message.ReadInt32() != Globals.Version)
            {
                Reject(peer, Globals.Version, PacketKickClient.Reason.VersionMismatch);
                return;
            }
            string username = message.ReadString();
            if (!MultiplayerSession.ValidName(username))
            {
                Reject(peer, "Недопустимый ник.");
                return;
            }
            var identity = new Guid(message.ReadBytes(16));
            if (identity == Guid.Empty || identity == Globals.UserData.UUID ||
                Globals.Players.Values.Any(other => other.UUID == identity))
            {
                Reject(peer, "Игрок с этим профилем уже в комнате. У каждого должен быть свой SRMP/userdata.json.");
                return;
            }

            var mods = new HashSet<string>(StringComparer.Ordinal);
            int count = message.ReadInt32();
            if (count < 0 || count > 512) throw new InvalidDataException("Invalid mod count.");
            for (int i = 0; i < count; ++i)
            {
                string mod = message.ReadString();
                if (string.IsNullOrEmpty(mod) || mod.Length > 512) throw new InvalidDataException("Invalid mod.");
                mods.Add(mod);
            }
            if (message.Position != message.LengthBits) throw new InvalidDataException("Authentication length mismatch.");
            mods.SymmetricExceptWith(Globals.Mods);
            if (mods.Count > 0)
            {
                Reject(peer, string.Join(", ", mods), PacketKickClient.Reason.ModsMismatch);
                return;
            }

            if (nextId > byte.MaxValue)
            {
                Reject(peer, "Исчерпаны номера игроков. Хосту нужно заново открыть мир.");
                return;
            }
            byte id = (byte)nextId++;
            var reply = new NetOutgoingMessage();
            reply.Write((ushort)PacketType.Authentication);
            reply.Write(id);
            reply.Write(Globals.Players.Count + 1);
            foreach (var member in Globals.Players.Values)
            {
                reply.Write(member.ID);
                reply.Write(member.Username);
                reply.Write(member.HasLoaded);
            }
            reply.Write(id);
            reply.Write(username);
            reply.Write(false);
            reply.Write(Globals.PartyID.ToByteArray());
            reply.Write((byte)SRSingleton<SceneContext>.Instance.GameModel.currGameMode);
            reply.Write(SRSingleton<GameContext>.Instance.AutoSaveDirector.SavedGame.GetName());
            if (!room.Send(peer, GameProtocol.Finish(reply))) return;

            var player = new GameObject($"{username} ({id})").AddComponent<NetworkPlayer>();
            player.ID = id;
            player.Username = username;
            player.UUID = identity;
            player.State = NetworkPlayerState.Connected;
            Globals.Players.Add(id, player);
            playerIds.Add(peer, id);
            peers.Add(id, peer);
            deadlines[peer] = Time.realtimeSinceStartup + 120;
            new PacketPlayerJoined { ID = id, Username = username }.SendToAllExcept(player, NetDeliveryMethod.ReliableOrdered);
            ChatUI.Instance.PlayerJoined(username);
            SRMP.Log($"Guest {id} authenticated.");
        }

        internal void CheckTimeout()
        {
            if (deadlines.Count == 0) return;
            foreach (var entry in deadlines.ToArray())
                if (Time.realtimeSinceStartup >= entry.Value)
                    Reject(entry.Key, "Истекло время подключения к комнате.");
        }

        private void Reject(int peer, object data, PacketKickClient.Reason reason = PacketKickClient.Reason.Custom)
        {
            room.Send(peer, GameProtocol.Serialize(new PacketKickClient { reason = reason, data = data }));
            room.Close(peer);
            RemoveGuest(peer);
        }

        public void DisconnectKick(NetworkPlayer player)
        {
            if (player != null && !player.IsLocal && peers.TryGetValue(player.ID, out int peer))
                Reject(peer, null, PacketKickClient.Reason.Kicked);
        }

        private void RemoveGuest(int peer)
        {
            deadlines.Remove(peer);
            if (!playerIds.TryGetValue(peer, out byte playerId)) return;
            playerIds.Remove(peer);
            peers.Remove(playerId);
            if (!Globals.Players.TryGetValue(playerId, out var player)) return;
            Globals.Players.Remove(playerId);
            if (player == null) return;
            var wasConnected = player.State == NetworkPlayerState.Connected;
            player.State = NetworkPlayerState.Disconnected;
            try
            {
                if (wasConnected)
                {
                    try
                    {
                        player.OnLeft();
                    }
                    catch (Exception exception)
                    {
                        SRMP.Log($"Player {playerId} ownership cleanup failed: {exception}");
                    }
                    if (player.HasLoaded && Globals.GameLoaded)
                    {
                        try
                        {
                            player.Save();
                        }
                        catch (Exception exception)
                        {
                            SRMP.Log($"Could not save player {playerId}: {exception}");
                            ChatUI.Instance.AddSystemMessage("Не удалось сохранить позицию игрока {0}.", player.Username);
                        }
                        Patches.MultiplayerSave.Checkpoint("guest left");
                    }
                    new PacketPlayerLeft { ID = playerId }.SendToAll(NetDeliveryMethod.ReliableOrdered);
                    ChatUI.Instance.PlayerLeft(player.Username);
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(player.gameObject);
            }
        }

        internal void AnnounceShutdown()
        {
            if (status == ServerStatus.Running)
                SendPacketToAll(new PacketKickClient
                {
                    reason = PacketKickClient.Reason.Custom,
                    data = "Хост закрыл комнату."
                });
        }

        internal void Shutdown()
        {
            status = ServerStatus.Stopped;
            if (Instance == this) Instance = null;
            peers.Clear();
            playerIds.Clear();
            deadlines.Clear();
        }
    }
}
