using HarmonyLib;
using SRMultiplayer.Networking;
using UnityEngine;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(GadgetChickenCloner))]
    [HarmonyPatch("OnTriggerEnter")]
    class GadgetChickenCloner_OnTriggerEnter
    {
        static bool Prefix(GadgetChickenCloner __instance, Collider collider)
        {
            if (!Globals.IsMultiplayer) return true;

            var entity = collider.GetComponent<NetworkActor>();
            return (entity != null && entity.IsLocal);
        }
    }
}
