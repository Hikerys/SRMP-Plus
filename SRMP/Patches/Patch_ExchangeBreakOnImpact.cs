using HarmonyLib;
using SRMultiplayer.Networking;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(ExchangeBreakOnImpact))]
    [HarmonyPatch("BreakOpen")]
    class ExchangeBreakOnImpact_BreakOpen
    {
        static bool Prefix(ExchangeBreakOnImpact __instance)
        {
            // if  multiplayer, only the server can trigger the impact
            if (!Globals.IsMultiplayer) return true;

            var entity = __instance.GetComponent<NetworkActor>();

            SRMP.Log("Exchange Box Break: " + (entity != null && entity.IsLocal), "EXCHANGE");

            // if the box exists and the entity is local process the break
            return (entity != null && entity.IsLocal);
        }
    }
}
