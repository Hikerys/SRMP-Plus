using MonomiPark.SlimeRancher.Regions;
using SRMultiplayer.Packets;
using System;
using System.Collections.Generic;
using System.Linq;
#if SRML
using HarmonyLib;
#endif
using Lidgren.Network;
using UnityEngine;

namespace SRMultiplayer.Networking
{
    public class NetworkRegion : MonoBehaviour
    {
        public Region Region;
        public RanchCellFastForwarder FastForwarder;

        public int ID;
        public byte Owner;
        public bool IsLocal { get { return Owner != 0 && Owner == Globals.LocalID; } }
        public List<NetworkPlayer> Players = new List<NetworkPlayer>();
        public Action OnBecameOwner;

        public void AddPlayer(NetworkPlayer player)
        {
            if (Players.Contains(player))
                return;

            if (Players.Count == 0 && FastForwarder != null)
            {
                SRSingleton<GameContext>.Instance.StartCoroutine(FastForwarder.OnFastForward());
            }

            Players.Add(player);
            player.Regions.Add(this);
            if (player.IsLocal)
                return;

            var netActors = Region.members.Data.Select(m => m?.GetComponent<NetworkActor>())
                .Where(a => a != null && !a.KnownPlayers.Contains(player)).ToList();
            foreach (var netActor in netActors)
            {
                netActor.KnownPlayers.Add(player);
            }

            var nicknamesEnabled = Globals.NicknamesModInstalled;
            new PacketActors()
            {
                Actors = netActors.Select(a => new PacketActors.ActorData()
                {
                    ID = a.ID,
                    Ident = a.Ident,
                    RegionSet = a.RegionSet,
                    Owner = a.Owner,
                    Position = a.transform.position,
                    Rotation = a.transform.rotation,
                    AnimalModel = a.Reproduce != null ? a.Reproduce.model : null,
                    PlortModel = a.DestroyPlortAfterTime != null ? a.DestroyPlortAfterTime.plortModel : null,
                    SlimeModel = a.SlimeEat != null ? a.SlimeEat.slimeModel : null,
                    ProduceModel = a.ResourceCycle != null ? a.ResourceCycle.model : null,
#if SRML
                    NicknameModValue = nicknamesEnabled ? (string)a.GetComponent(AccessTools.TypeByName("Nicknames.SlimeNickname")).GetField("Name") : null,
#endif
                }).ToList()
            }.Send(player, NetDeliveryMethod.ReliableOrdered);
        }

        public void RemovePlayer(NetworkPlayer player)
        {
            if (Players.RemoveAll(member => member == player) != 0)
            {
                player.Regions.RemoveAll(region => region == this);

                var scene = SRSingleton<SceneContext>.Instance;
                if (Players.Count == 0 && FastForwarder != null && scene != null)
                {
                    FastForwarder.model.hibernationTime = scene.TimeDirector.WorldTime();
                }
            }
        }

        public void TakeOwnership()
        {
            if (Globals.IsServer)
            {
                PublishOwnership(Globals.LocalID);
                return;
            }

            new PacketRegionOwner()
            {
                ID = ID,
                Owner = Globals.LocalID
            }.Send(NetDeliveryMethod.ReliableOrdered);
        }

        public void DropOwnership()
        {
            if (Globals.IsServer)
            {
                PublishOwnership(GetRemainingOwner(Globals.LocalID));
                return;
            }

            SetOwnership(0, claimUnowned: false);

            new PacketRegionOwner()
            {
                ID = ID,
                Owner = 0
            }.Send(NetDeliveryMethod.ReliableOrdered);
        }

        internal byte GetRemainingOwner(byte departing)
        {
            if (Globals.LocalID != departing && IsRegionActive)
                return Globals.LocalID;

            return Players
                .Where(player => player != null && player.ID != departing && player.HasLoaded &&
                    Globals.Players.TryGetValue(player.ID, out var current) && current == player)
                .Select(player => player.ID)
                .DefaultIfEmpty((byte)0)
                .Min();
        }

        internal void PublishOwnership(byte owner)
        {
            SetOwnership(owner, claimUnowned: false);
            new PacketRegionOwner { ID = ID, Owner = owner }.SendToAll(NetDeliveryMethod.ReliableOrdered);
        }

        public void SetOwnership(byte id)
        {
            SetOwnership(id, claimUnowned: true);
        }

        internal void SetOwnership(byte id, bool claimUnowned)
        {
            if (Owner == id)
                return;

            Owner = id;

            if (IsLocal)
            {
                OnBecameOwner?.Invoke();
            }
            if (claimUnowned && Owner == 0 && IsRegionActive)
            {
                TakeOwnership();
            }
        }

        private bool IsRegionActive => Region != null && Region.root != null && Region.root.activeInHierarchy;
    }
}
