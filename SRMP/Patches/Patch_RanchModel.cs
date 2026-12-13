using HarmonyLib;
using MonomiPark.SlimeRancher.DataModel;
using SRMultiplayer.Packets;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(RanchModel))]
    [HarmonyPatch("SelectPalette")]
    class RanchModel_SelectPalette
    {
        static void Prefix(RanchDirector.PaletteType type, RanchDirector.Palette pal)
        {
            if (!Globals.IsMultiplayer || Globals.HandlePacket || !Globals.ClientLoaded) return;

            new PacketWorldSelectPalette()
            {
                Type = (byte)type,
                Pal = (ushort)pal
            }.Send();
        }
    }
}
