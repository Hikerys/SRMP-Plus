using HarmonyLib;
using SRMultiplayer.Networking;
using UnityEngine;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(Nutcracker))]
    [HarmonyPatch("DoCrack")]
    class Nutcracker_DoCrack
    {
        static bool Prefix(Nutcracker __instance, GameObject toCrack)
        {
            if (!Globals.IsMultiplayer) return true;

            var netActor = toCrack.GetComponent<NetworkActor>();
            if (netActor != null && !netActor.IsLocal)
            {
                __instance.GetComponent<NetworkNutcracker>().Crack(toCrack);
                return false;
            }
            return true;
        }
    }
}
