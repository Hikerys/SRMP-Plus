using HarmonyLib;
using UnityEngine;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(TimeDirector))]
    [HarmonyPatch("Update")]
    class FIX_TimeDirector_DelayedUnpause
    {
        static void Postfix(TimeDirector __instance)
        {
            if (Globals.IsMultiplayer)
            {
                Time.timeScale = 1f;
            }

            if (Globals.PauseState == PauseState.Pause && __instance.pauserCount <= 0)
            {
                Globals.PauseState = PauseState.Playing;
            }
        }
    }

    [HarmonyPatch(typeof(TimeDirector))]
    [HarmonyPatch("Pause")]
    class FIX_TimeDirector_Pause
    {
        static void Postfix(TimeDirector __instance)
        {
            if (__instance.pauserCount > 0)
            {
                Globals.PauseState = PauseState.Pause;
            }
        }
    }

    // InputDirector reads enabled action sets to infer the mode. Let the original
    // setter enable just one set, even while the multiplayer simulation keeps running.
    [HarmonyPatch(typeof(SRInput), "SetInputMode", typeof(SRInput.InputMode), typeof(int))]
    class FIX_SRInput_SetInputMode
    {
        static bool Prefix(SRInput __instance, SRInput.InputMode __0, int __1)
        {
            if (!Globals.IsMultiplayer || __0 != SRInput.InputMode.PAUSE) return true;
            var stack = __instance.inputModeStack;
            foreach (var entry in stack.entryStack)
            {
                if (entry.handle != __1 || entry.inputMode != __0) continue;
                // Repeated enable of the same UI must not push another handle or
                // disturb a modal dialog that sits above it.
                if (stack.Peek() == __0 && __instance.GetInputMode() != __0)
                    __instance.SetInputMode(__0);
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(MapUI))]
    [HarmonyPatch("OpenMap")]
    class FIX_MapUI_OpenMap
    {
        static void Postfix(MapUI __instance)
        {
            if (Globals.IsMultiplayer && !__instance.GetComponent<MapPlayerNames>())
                __instance.gameObject.AddComponent<MapPlayerNames>();

            // Fix input mode not refreshing after dying
            SRInput.instance.SetInputMode(SRInput.InputMode.PAUSE);
        }
    }

    [HarmonyPatch(typeof(vp_FPInput))]
    [HarmonyPatch("Update")]
    class FIX_FPInput_Pause
    {
        private static bool initialAllowInput = false;

        static void Prefix(vp_FPInput __instance)
        {
            if (Globals.IsMultiplayer && Globals.PauseState == PauseState.Pause)
            {
                // Save the initial state of the input
                initialAllowInput = __instance.m_AllowGameplayInput;

                // Disable input so that we don't move when "paused"
                __instance.m_AllowGameplayInput = false;
            }
        }

        static void Postfix(vp_FPInput __instance)
        {
            if (Globals.IsMultiplayer && Globals.PauseState == PauseState.Pause)
            {
                // Restore any initial value after we've blocked the input
                // since I have no idea if it should have been initially disabled
                __instance.m_AllowGameplayInput = initialAllowInput;
            }
        }
    }

    [HarmonyPatch(typeof(PauseMenu))]
    [HarmonyPatch("Update")]
    class FIX_PauseMenu_Update
    {
        static bool Prefix(PauseMenu __instance)
        {
            if (!Globals.IsMultiplayer) return true;

            if ((SRInput.Actions.menu.WasPressed || SRInput.PauseActions.unmenu.WasPressed) && !__instance.timeDir.IsFastForwarding())
            {
                if (__instance.pauseUI.activeSelf)
                {
                    if (__instance.timeDir.ExactlyOnePauser() && !__instance.suppressUnpause)
                    {
                        __instance.UnPauseGame();
                    }
                }
                else if (Globals.PauseState == PauseState.Playing)
                {
                    __instance.PauseGame();
                }
            }
            else if (SRInput.PauseActions.cancel.WasPressed && !__instance.suppressUnpause && __instance.pauseUI.activeSelf && __instance.timeDir.ExactlyOnePauser())
            {
                __instance.UnPauseGame();
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(CrosshairUI))]
    [HarmonyPatch("Update")]
    class FIX_CrosshairUI_Update
    {
        static bool Prefix()
        {
            if (!Globals.IsMultiplayer) return true;

            return Globals.PauseState == PauseState.Playing;
        }
    }

    [HarmonyPatch(typeof(Flashlight))]
    [HarmonyPatch("Update")]
    class FIX_Flashlight_Update
    {
        static bool Prefix()
        {
            if (!Globals.IsMultiplayer) return true;

            return Globals.PauseState == PauseState.Playing;
        }
    }

    [HarmonyPatch(typeof(UIDetector))]
    [HarmonyPatch("InteractionEnabled")]
    class FIX_UIDetector_InteractionEnabled
    {
        static bool Prefix(ref bool __result)
        {
            if (!Globals.IsMultiplayer) return true;

            if (Globals.PauseState == PauseState.Pause)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(WeaponVacuum))]
    [HarmonyPatch("Update")]
    class FIX_WeaponVacuum_Update
    {
        static bool Prefix()
        {
            if (!Globals.IsMultiplayer) return true;

            return Globals.PauseState == PauseState.Playing;
        }
    }

    [HarmonyPatch(typeof(vp_FPCamera))]
    [HarmonyPatch("Update")]
    class FIX_vp_FPCamera_Update
    {
        static bool Prefix()
        {
            if (!Globals.IsMultiplayer) return true;

            return Globals.PauseState == PauseState.Playing;
        }
    }

    [HarmonyPatch(typeof(vp_FPCamera))]
    [HarmonyPatch("LateUpdate")]
    class FIX_vp_FPCamera_LateUpdate
    {
        static bool Prefix()
        {
            if (!Globals.IsMultiplayer) return true;

            return Globals.PauseState == PauseState.Playing;
        }
    }

    [HarmonyPatch(typeof(vp_FPCamera))]
    [HarmonyPatch("FixedUpdate")]
    class FIX_vp_FPCamera_FixedUpdate
    {
        static bool Prefix()
        {
            if (!Globals.IsMultiplayer) return true;

            return Globals.PauseState == PauseState.Playing;
        }
    }
}
