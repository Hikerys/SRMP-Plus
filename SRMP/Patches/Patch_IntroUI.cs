using HarmonyLib;
using UnityEngine;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(IntroUI))]
    [HarmonyPatch("Awake")]
    class IntroUI_Awake
    {
        static void Postfix(IntroUI __instance)
        {
            if (Globals.IsMultiplayer)
            {
                GameObject.Destroy(__instance.gameObject);
            }
        }
    }
}
