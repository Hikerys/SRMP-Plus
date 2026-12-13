using HarmonyLib;
using SRMultiplayer.Networking;
using UnityEngine;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(Identifiable))]
    [HarmonyPatch("OnDestroy")]
    class Identifiable_OnDestroy
    {
        static void Postfix(Identifiable __instance)
        {
            var actor = __instance.GetComponent<NetworkActor>();
            if (actor != null && Globals.Actors.TryGetValue(actor.ID, out var registered) && registered == actor)
                Globals.Actors.Remove(actor.ID);
        }
    }
}

namespace SRMultiplayer.Patches
{
    // The food index may still contain a destroyed Unity object for a frame.
    [HarmonyPatch(typeof(Identifiable), nameof(Identifiable.IsEdible), typeof(GameObject))]
    internal static class SkipDestroyedFood
    {
        static bool Prefix(GameObject __0, ref bool __result)
        {
            if (__0 != null) return true;
            __result = false;
            return false;
        }
    }
}
