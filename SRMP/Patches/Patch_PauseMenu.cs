using HarmonyLib;
using SRMultiplayer.Networking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using UnityEngine;

namespace SRMultiplayer.Patches
{
    [HarmonyPatch(typeof(PauseMenu))]
    [HarmonyPatch("Quit")]
    class PauseMenu_Quit
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            var save = AccessTools.Method(typeof(AutoSaveDirector), nameof(AutoSaveDirector.SaveAllNow));
            int saveIndex = code.FindIndex(instruction => instruction.Calls(save));

            // The false branch stays in the current game. Close only on the success path,
            // before OnSessionEnded and scene unloading dispose the world.
            if (saveIndex >= 0 && saveIndex + 2 < code.Count &&
                (code[saveIndex + 1].opcode == OpCodes.Brfalse_S || code[saveIndex + 1].opcode == OpCodes.Brfalse))
            {
                var close = AccessTools.Method(typeof(PauseMenu_Quit), nameof(CloseMultiplayerSession));
                code.Insert(saveIndex + 2, new CodeInstruction(OpCodes.Call, close));
            }
            else
            {
                Debug.LogWarning("[SRMP+] Pause menu save sequence not recognized; using scene-change cleanup.");
            }
            return code;
        }

        internal static void CloseMultiplayerSession()
        {
            try
            {
                MultiplayerSession.Instance?.CloseAfterSave();
            }
            catch (Exception error)
            {
                Debug.LogWarning("[SRMP+] Could not close multiplayer session: " + error.Message);
            }
        }
    }
}
