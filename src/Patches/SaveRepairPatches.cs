using System;
using System.Collections.Generic;
using HarmonyLib;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Save-state repairs, hooked into GameManager.FixUpSaveState (the game's own
    /// save sanitation pass, executed on every load and save).
    ///
    /// Three repairs are performed for saves that use a mod starting crest:
    ///
    ///  1. Equipped-crest repair. Older mod versions falsified crest unlock
    ///     states, which could strand a save on a crest that is not unlocked
    ///     (typically the locked Hunter Crest after The Slab capture sequence),
    ///     leaving the player unable to attack or switch crests. If the equipped
    ///     crest is not actually unlocked, re-equip the best unlocked candidate.
    ///
    ///  2. Curse-cure repair. The Belltown doctor's curse treatment is designed
    ///     as a one-time event: it consumes the collected spines and sets
    ///     BelltownDoctorCuredCurse. A player who started with the Cursed Crest,
    ///     used the treatment and got cursed again in Act 3 would soft-lock.
    ///     If the save is cursed while the treatment is already spent, the
    ///     treatment is re-enabled and the spines are handed back.
    ///
    ///  3. Curse handover. A Cursed start that already went through the curse
    ///     scene without receiving the Hunter Crest gets it now.
    /// </summary>
    internal static class SaveRepairPatches
    {
        public static void Install(Harmony harmony)
        {
            try
            {
                harmony.Patch(
                    AccessTools.Method(typeof(GameManager), "FixUpSaveState"),
                    postfix: new HarmonyMethod(typeof(SaveRepairPatches), "FixUpSaveState_Postfix"));

                CrestChoicePlugin.Log.LogInfo("Save repair patches installed");
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Failed to install save repair patches: " + e);
            }
        }

        private static void FixUpSaveState_Postfix(GameManager __instance)
        {
            if (!ModSession.IsActive)
            {
                return;
            }
            try
            {
                PlayerData playerData = __instance.playerData;
                if (playerData == null || playerData.ToolEquips == null)
                {
                    return;
                }
                RepairEquippedCrest(__instance, playerData);
                RepairCurseCure(playerData);
                CrestHandoverPatches.CompleteMissedCurseHandover(playerData);
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error in save repair: " + e);
            }
        }

        // ------------------------------------------------------------------
        // Equipped crest
        // ------------------------------------------------------------------

        private static void RepairEquippedCrest(GameManager gameManager, PlayerData playerData)
        {
            string current = playerData.CurrentCrestID;

            // The hidden Cloakless crest is legitimately equipped (and never
            // "unlocked") during The Slab sequence; the game restores it itself.
            // The same goes for the Cursed Crest: the curse scene equips it without
            // unlocking it and saves right afterwards, so "repairing" it here would
            // lift the curse and cut off the doctor's quest and the Witch Crest.
            // Temporarily equipped crests (memory sequences) may be locked too.
            if (current == CrestRegistry.CloaklessCrestId || current == CrestRegistry.CursedCrestId ||
                playerData.IsCurrentCrestTemp)
            {
                return;
            }

            if (!string.IsNullOrEmpty(current) && playerData.ToolEquips.GetData(current).IsUnlocked)
            {
                return; // equipped crest is fine
            }

            string replacement = FindBestUnlockedCrest(playerData);
            if (replacement == null)
            {
                // Deeply broken save: no crest unlocked at all. Restore the chosen
                // starting crest (the Hunter Crest for Cloakless, which cannot be
                // "unlocked") so the save becomes playable again.
                replacement = ModSession.Handover == HandoverKind.SlabRecovery
                    ? CrestRegistry.DefaultCrestId
                    : ModSession.StartingCrest.Id;
                playerData.ToolEquips.SetData(replacement, new ToolCrestsData.Data { IsUnlocked = true });
                if (replacement == CrestRegistry.DefaultCrestId)
                {
                    ModSession.MarkHandoverDone();
                }
            }

            CrestChoicePlugin.Log.LogWarning(
                "Save repair: equipped crest '" + current + "' is not unlocked, switching to '" + replacement + "'");
            playerData.CurrentCrestID = replacement;

            // Same follow-up the game performs after its own Cloakless restore.
            if (gameManager.hero_ctrl != null)
            {
                gameManager.hero_ctrl.ResetAllCrestState();
            }
        }

        private static string FindBestUnlockedCrest(PlayerData playerData)
        {
            List<string> candidates = new List<string>();

            // Prefer the crest the player was wearing before, then the chosen
            // starting crest, then anything else the save has unlocked.
            if (!string.IsNullOrEmpty(playerData.PreviousCrestID) &&
                playerData.PreviousCrestID != CrestRegistry.CloaklessCrestId)
            {
                candidates.Add(playerData.PreviousCrestID);
            }
            candidates.Add(ModSession.StartingCrest.Id);
            foreach (CrestOption option in CrestRegistry.Options)
            {
                candidates.Add(option.Id);
            }

            foreach (string candidate in candidates)
            {
                if (candidate == CrestRegistry.CloaklessCrestId)
                {
                    continue; // hidden crest, never a valid permanent equip
                }
                if (playerData.ToolEquips.GetData(candidate).IsUnlocked)
                {
                    return candidate;
                }
            }
            return null;
        }

        // ------------------------------------------------------------------
        // Belltown doctor curse cure
        // ------------------------------------------------------------------

        private static void RepairCurseCure(PlayerData playerData)
        {
            if (!playerData.IsAnyCursed || !playerData.BelltownDoctorCuredCurse)
            {
                return;
            }

            // The doctor's dialogue consumes and checks the spines through the
            // collectable-item system, so the item has to be handed back as well.
            // If the manager is not up yet, skip; FixUpSaveState runs again on
            // every save, so the repair retries until it can complete in full.
            CollectableItemManager manager = ManagerSingleton<CollectableItemManager>.UnsafeInstance;
            if (manager == null)
            {
                manager = ManagerSingleton<CollectableItemManager>.Instance;
            }
            if (manager == null)
            {
                CrestChoicePlugin.Log.LogInfo(
                    "Save repair: cure repair postponed (collectable manager not ready)");
                return;
            }

            playerData.BelltownDoctorCuredCurse = false;
            playerData.CollectedCommonSpine = true;
            GrantSpines(manager);

            CrestChoicePlugin.Log.LogWarning(
                "Save repair: player is cursed but the doctor's one-time cure was already used - " +
                "the treatment has been made available again");
        }

        private static void GrantSpines(CollectableItemManager manager)
        {
            try
            {
                CollectableItem spines = null;
                foreach (CollectableItem item in manager.GetAllCollectables())
                {
                    if (item == null || item.name.IndexOf("Spine", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                    spines = item;
                    if (item.name.Equals("Common Spine", StringComparison.OrdinalIgnoreCase))
                    {
                        break; // exact match, stop looking
                    }
                }

                if (spines == null)
                {
                    CrestChoicePlugin.Log.LogWarning(
                        "Save repair: no spine collectable found in the item list; " +
                        "only the doctor's dialogue flags were reset");
                    return;
                }

                if (spines.CollectedAmount > 0)
                {
                    CrestChoicePlugin.Log.LogInfo(
                        "Save repair: player already holds '" + spines.name + "', nothing granted");
                    return;
                }

                CollectableItemManager.AddItem(spines, 1);
                CrestChoicePlugin.Log.LogInfo("Save repair: granted 1x '" + spines.name + "' for the doctor's cure");
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Save repair: failed to grant the spine item: " + e);
            }
        }
    }
}
