using System;
using HarmonyLib;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Intercepts the "start new game" flow of the main menu and shows the crest
    /// selection screen first. A simple re-entrancy flag (instead of the previous
    /// unpatch/repatch dance) lets the selection screen resume the original flow.
    /// </summary>
    internal static class MenuPatches
    {
        private static bool suppressIntercept;

        public static void Install(Harmony harmony)
        {
            try
            {
                harmony.Patch(
                    AccessTools.Method(typeof(UIManager), "StartNewGame", new[] { typeof(bool), typeof(bool) }),
                    prefix: new HarmonyMethod(typeof(MenuPatches), "UIManagerStartNewGame_Prefix"));

                CrestChoicePlugin.Log.LogInfo("Menu patches installed");
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Failed to install menu patches: " + e);
            }
        }

        private static bool UIManagerStartNewGame_Prefix(UIManager __instance, bool permaDeath, bool bossRush)
        {
            if (suppressIntercept)
            {
                return true;
            }
            try
            {
                CrestSelectionScreen.Show(__instance, permaDeath, bossRush);
                return false;
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error showing crest selection, starting game normally: " + e);
                // The new save must not inherit a choice made for an older save in this slot.
                GameManager gameManager = GameManager.instance;
                if (gameManager != null)
                {
                    CrestChoicePlugin.SlotConfig.SetCrestId(gameManager.profileID, CrestRegistry.DefaultCrestId);
                }
                return true;
            }
        }

        /// <summary>Resumes the vanilla new-game flow without re-triggering the selection screen.</summary>
        public static void ContinueStartNewGame(UIManager uiManager, bool permaDeath, bool bossRush)
        {
            if (uiManager == null)
            {
                CrestChoicePlugin.Log.LogError("Cannot continue new game: UIManager is gone");
                return;
            }
            suppressIntercept = true;
            try
            {
                uiManager.StartNewGame(permaDeath, bossRush);
            }
            finally
            {
                suppressIntercept = false;
            }
        }
    }
}
