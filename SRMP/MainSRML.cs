#if SRML
using SRML;
using SRMultiplayer.Patches.ModCompat;

namespace SRMultiplayer
{
    public class MainSRML : ModEntryPoint
    {
        public override void Load()
        {
            if (Bootstrap.Load(HarmonyInstance) && SRModLoader.IsModPresent("nicknames"))
                SRMP.CompatPatch(HarmonyInstance, "Nicknames.NicknameCommand", "Execute", typeof(NicknameCommand_Execute));
        }
    }
}
#endif
