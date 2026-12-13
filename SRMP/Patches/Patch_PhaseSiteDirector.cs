using HarmonyLib;
using System.Linq;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(PhaseSiteDirector))]
    [HarmonyPatch("RefreshTotalPhaseableObjects")]
    class PhaseSiteDirector_RefreshTotalPhaseableObjects
    {
        static void Postfix(PhaseSiteDirector __instance)
        {
            Globals.LemonTrees = __instance.worldModel.occupiedPhaseSites.ToList();
        }
    }
}
