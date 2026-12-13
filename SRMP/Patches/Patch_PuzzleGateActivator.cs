using HarmonyLib;
using SRMultiplayer.Packets;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(PuzzleGateActivator))]
    [HarmonyPatch("DoDeactivateSequence")]
    class PuzzleGateActivator_DoDeactivateSequence
    {
        static void Prefix(PuzzleGateActivator __instance)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return;

            new PacketPuzzleGateActivate()
            {
            }.Send();
        }
    }
}
