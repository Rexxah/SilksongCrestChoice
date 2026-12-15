using System;
using HarmonyLib;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Activates the mod session when a save is created or loaded and applies the
    /// chosen starting crest to freshly created player data.
    /// </summary>
    internal static class NewGamePatches
    {
        public static void Install(Harmony harmony)
        {
            try
            {
                // New game: session must be active before PlayerData is created.
                harmony.Patch(
                    AccessTools.Method(typeof(GameManager), "StartNewGame", new[] { typeof(bool), typeof(bool) }),
                    prefix: new HarmonyMethod(typeof(NewGamePatches), "GameManagerStartNewGame_Prefix"));

                // Loading an existing save: both public overloads funnel into the same routine.
                foreach (var method in typeof(GameManager).GetMethods())
                {
                    if (method.Name == "LoadGameFromUI")
                    {
                        harmony.Patch(method,
                            postfix: new HarmonyMethod(typeof(NewGamePatches), "LoadGameFromUI_Postfix"));
                    }
                }

                harmony.Patch(
                    AccessTools.Method(typeof(PlayerData), "SetupNewPlayerData", new[] { typeof(bool) }),
                    postfix: new HarmonyMethod(typeof(NewGamePatches), "SetupNewPlayerData_Postfix"));

                CrestChoicePlugin.Log.LogInfo("New game / load patches installed");
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Failed to install new game patches: " + e);
            }
        }

        private static void GameManagerStartNewGame_Prefix(GameManager __instance)
        {
            try
            {
                ModSession.Activate(__instance.profileID);
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error activating session for new game: " + e);
            }
        }

        private static void LoadGameFromUI_Postfix(int saveSlot)
        {
            try
            {
                ModSession.Activate(saveSlot);
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error activating session for loaded game: " + e);
            }
        }

        /// <summary>
        /// Runs after the game initialised fresh player data (new save only).
        /// Unlocks and equips the chosen crest (with all earlier versions for an
        /// evolution) and - unless the start is part of the Hunter line - locks the
        /// Hunter Crest; it is handed over later (see <see cref="CrestHandoverPatches"/>).
        /// </summary>
        private static void SetupNewPlayerData_Postfix(PlayerData __instance)
        {
            CrestOption option = ModSession.StartingCrest;
            if (option == null)
            {
                return;
            }
            try
            {
                foreach (string crestId in option.UnlockedAtStart)
                {
                    __instance.ToolEquips.SetData(crestId, new ToolCrestsData.Data { IsUnlocked = true });
                }

                if (option.Handover != HandoverKind.None)
                {
                    __instance.ToolEquips.SetData(CrestRegistry.DefaultCrestId, new ToolCrestsData.Data { IsUnlocked = false });
                }

                // Vanilla sets this flag when the Seafarer Crest is upgraded; keep the
                // save consistent with an upgraded crest (it is also worth 1% completion).
                if (option.Id == CrestRegistry.SeafarerUpgradeId)
                {
                    __instance.upgradedSeafarerCrest = true;
                }

                // Cloakless is equipped exactly like the game does it in The Slab:
                // worn, but never unlocked.
                __instance.CurrentCrestID = option.Id;
                __instance.PreviousCrestID = string.Empty;
                __instance.IsCurrentCrestTemp = false;

                CrestChoicePlugin.Log.LogInfo(
                    "New save initialised with starting crest '" + option.Id + "' (unlocked: " +
                    (option.UnlockedAtStart.Length > 0 ? string.Join(", ", option.UnlockedAtStart) : "none") + ")");
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error applying starting crest to new player data: " + e);
            }
        }
    }
}
