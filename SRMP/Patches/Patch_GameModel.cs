using HarmonyLib;
using MonomiPark.SlimeRancher.DataModel;
using MonomiPark.SlimeRancher.Regions;
using Lidgren.Network;
using SRMultiplayer.Networking;
using SRMultiplayer.Packets;
using System.Linq;
using UnityEngine;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(GameModel))]
    [HarmonyPatch("RegisterStartingActor")]
    class GameModel_RegisterStartingActor
    {
        static bool Prefix(GameObject actorObj)
        {
            Identifiable.Id id = Identifiable.GetId(actorObj);

            if (!Globals.IsClient || Identifiable.SCENE_OBJECTS.Contains(id) || id == Identifiable.Id.NONE) return true;

            GameObject.Destroy(actorObj);
            return false;
        }
    }

    [HarmonyPatch(typeof(GameModel))]
    [HarmonyPatch("RegisterActor")]
    class GameModel_RegisterActor
    {
        static void Postfix(long actorId, GameObject gameObj, RegionRegistry.RegionSetId regionSetId)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return;

            Identifiable.Id id = Identifiable.GetId(gameObj);
            if (id != Identifiable.Id.NONE && id != Identifiable.Id.PLAYER && !Identifiable.SCENE_OBJECTS.Contains(id))
            {
                if (!SlimeShot.Stage(gameObj, id, regionSetId))
                    Publish(gameObj, id, regionSetId);
            }
        }

        internal static void Publish(GameObject gameObj, Identifiable.Id id, RegionRegistry.RegionSetId regionSetId)
        {
            if (gameObj.GetComponent<NetworkActor>() != null) return;
            var netActor = gameObj.AddComponent<NetworkActor>();
            netActor.ID = Utils.GetRandomActorID();
            netActor.Owner = Globals.LocalID;
            netActor.Ident = (ushort)id;
            netActor.RegionSet = (byte)regionSetId;
            netActor.PositionRotationUpdate(gameObj.transform.position, gameObj.transform.rotation, true);
            if (Globals.IsServer)
            {
                netActor.KnownPlayers.AddRange(Globals.Players.Values.Where(p => p.HasLoaded));
            }

            new PacketActorSpawn()
            {
                ID = netActor.ID,
                Ident = (ushort)id,
                Owner = netActor.Owner,
                RegionSet = (byte)regionSetId,
                Position = gameObj.transform.position,
                Rotation = gameObj.transform.rotation
            }.Send(NetDeliveryMethod.ReliableOrdered);
            Globals.Actors.Add(netActor.ID, netActor);
        }
    }

    [HarmonyPatch(typeof(GameModel))]
    [HarmonyPatch("DestroyActorModel")]
    class GameModel_DestroyActorModel
    {
        static void Postfix(GameObject __0)
        {
            if (!Globals.IsMultiplayer || !Globals.GameLoaded || Globals.HandlePacket || __0 == null)
                return;

            var actor = __0.GetComponent<NetworkActor>();
            if (actor == null || (!Globals.IsServer && !actor.IsLocal) ||
                !Globals.Actors.TryGetValue(actor.ID, out var registered) || registered != actor)
                return;

            // DestroyActorModel is called for gameplay deletions. Unity's OnDestroy
            // also runs when a guest unloads the scene and must never delete the host's actors.
            Globals.Actors.Remove(actor.ID);
            new PacketActorDestroy { ID = actor.ID }.Send(NetDeliveryMethod.ReliableOrdered);
        }
    }

    [HarmonyPatch(typeof(GameModel))]
    [HarmonyPatch("RegisterLandPlot")]
    class GameModel_RegisterLandPlot
    {
        static void Postfix(string plotId, GameObject plotLocObj)
        {
            var netLandplot = plotLocObj.GetOrAddComponent<NetworkLandplot>();
            netLandplot.Plot = plotLocObj.GetComponentInChildren<LandPlot>(true);
        }
    }

    [HarmonyPatch(typeof(GameModel))]
    [HarmonyPatch("RegisterResourceSpawner")]
    class GameModel_RegisterResourceSpawner
    {
        static void Postfix(Vector3 pos, SpawnResourceModel.Participant part)
        {
            var netSpawnResource = ((SpawnResource)part).gameObject.GetOrAddComponent<NetworkSpawnResource>();
            netSpawnResource.ID = ((SpawnResource)part).gameObject.GetGameObjectPath().GetHashCode();
            netSpawnResource.SpawnResource = ((SpawnResource)part);
            if (netSpawnResource.LandPlot == null)
                netSpawnResource.LandPlot = ((SpawnResource)part).GetComponentInParent<NetworkLandplot>(true);
            if (netSpawnResource.Region == null)
                netSpawnResource.Region = ((SpawnResource)part).GetComponentInParent<NetworkRegion>(true);

            if (!Globals.SpawnResources.ContainsKey(netSpawnResource.ID))
            {
                Globals.SpawnResources.Add(netSpawnResource.ID, netSpawnResource);
            }
        }
    }
}
