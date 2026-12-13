using HarmonyLib;
using SRMultiplayer.Packets;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(PuzzleSlot))]
    [HarmonyPatch("ActivateOnFill")]
    class PuzzleSlot_ActivateOnFill
    {
        static void Prefix(PuzzleSlot __instance)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket) return;

            new PacketPuzzleSlotFilled()
            {
                ID = __instance.id
            }.Send();
        }
    }
}
