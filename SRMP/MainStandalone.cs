#if Standalone
using HarmonyLib;
using UnityCoreMod;

namespace SRMultiplayer
{
    public class MainStandalone : IUnityMod
    {
        public void Load() => Bootstrap.Load(new Harmony("hikerys.srmp.plus"));

        public void Unload() { }
    }
}
#endif
