using System;
using HarmonyLib;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Gives Hornet the crest she was captured with when she recovers her gear in
    /// The Slab.
    ///
    /// The capture equips the hidden Cloakless crest and keeps the worn crest in
    /// PlayerData.PreviousCrestID. The recovery script (scene Slab_16) then runs
    /// three actions in a single FSM state:
    ///
    ///   1. ToolItemManager.ResetPreviousCrest()  - empties that crest's tool slots
    ///   2. PreviousCrestID = ""                  - forgets which crest it was
    ///   3. ToolItemManager.AutoEquip(null)       - equips the first visible crest
    ///
    /// The Hunter Crest is first in the game's crest list, so as soon as the player
    /// owns it the script always puts it on, whatever was worn before. For a run
    /// built around another starting crest this looks like the crest was taken
    /// away. The worn crest is therefore remembered in step 1 and handed to step 3.
    ///
    /// The tools stay unequipped, as in the unmodified game. Without a mod-managed
    /// start (<see cref="ModSession.IsActive"/>) nothing is changed.
    /// </summary>
    internal static class SlabRecoveryPatches
    {
        public static void Install(Harmony harmony)
        {
            try
            {
                harmony.Patch(
                    AccessTools.Method(typeof(ToolItemManager), "ResetPreviousCrest"),
                    prefix: new HarmonyMethod(typeof(SlabRecoveryPatches), "ResetPreviousCrest_Prefix"));

                // Runs before the handover prefix on the same method, which then sees
                // the restored crest instead of "whatever is visible first".
                harmony.Patch(
                    AccessTools.Method(typeof(ToolItemManager), "AutoEquip",
                        new[] { typeof(ToolCrest), typeof(bool), typeof(bool) }),
                    prefix: new HarmonyMethod(typeof(SlabRecoveryPatches), "AutoEquipCrest_Prefix")
                    {
                        priority = Priority.High
                    });

                CrestChoicePlugin.Log.LogInfo("Slab recovery patches installed");
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Failed to install Slab recovery patches: " + e);
            }
        }

        private static void ResetPreviousCrest_Prefix()
        {
            try
            {
                ModSession.PendingSlabRestore = null;

                PlayerData playerData = PlayerData.instance;
                if (!ModSession.IsActive || playerData == null ||
                    playerData.CurrentCrestID != CrestRegistry.CloaklessCrestId)
                {
                    return;
                }
                string worn = playerData.PreviousCrestID;
                if (!string.IsNullOrEmpty(worn) && worn != CrestRegistry.CloaklessCrestId)
                {
                    ModSession.PendingSlabRestore = worn;
                }
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error in ResetPreviousCrest prefix: " + e);
            }
        }

        private static void AutoEquipCrest_Prefix(ref ToolCrest crest, bool markTemp)
        {
            try
            {
                string worn = ModSession.PendingSlabRestore;
                if (worn == null)
                {
                    return;
                }
                ModSession.PendingSlabRestore = null;

                PlayerData playerData = PlayerData.instance;
                if (crest != null || markTemp || playerData == null ||
                    playerData.CurrentCrestID != CrestRegistry.CloaklessCrestId)
                {
                    return; // not the Slab recovery
                }

                ToolCrest wornCrest = ToolItemManager.GetCrestByName(worn);
                if (wornCrest == null || !wornCrest.IsUnlocked)
                {
                    // A save damaged by mod 2.2.0 can be captured wearing a locked
                    // crest; the game's own pick is the better choice then.
                    CrestChoicePlugin.Log.LogWarning(
                        "Slab recovery: '" + worn + "' is not unlocked, leaving the choice to the game");
                    return;
                }
                crest = wornCrest;
                CrestChoicePlugin.Log.LogInfo("Slab recovery: crest worn at capture restored ('" + worn + "')");
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error in Slab recovery auto-equip prefix: " + e);
            }
        }
    }
}
