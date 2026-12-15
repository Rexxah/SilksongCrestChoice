using System;
using System.Reflection;
using HarmonyLib;
using HutongGames.PlayMaker.Actions;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Implements the "crest handover": because the player already owns their
    /// chosen crest from the start, the chapel of that crest grants the Hunter
    /// Crest instead. Until then the Hunter Crest stays locked - including its
    /// upgrades from Eva, which are stored and applied together with it.
    ///
    /// Handover rules (see <see cref="HandoverKind"/>):
    ///  - Chapel:       obtaining the starting crest (its base version for an
    ///                  evolved start) grants the Hunter Crest; popup and
    ///                  auto-equip are redirected to it.
    ///  - CurseEvent:   the curse scene in Shellwood equips the Cursed Crest (the game
    ///                  never unlocks it); the Hunter Crest is granted at that
    ///                  moment, the curse itself is left untouched.
    ///  - SlabRecovery: Cloakless start. The Hunter Crest returns as soon as
    ///                  Hornet gets a crest again - she binds her first crest, or
    ///                  the game equips her belongings back in The Slab.
    ///
    /// Hooks:
    ///  1. ToolCrest.Unlock       - the single choke point every crest acquisition
    ///                              goes through (FSM UnlockCrest action, item
    ///                              pickups, shops, NPC rewards). Unlocking the
    ///                              starting crest = binding its chapel: the Hunter
    ///                              Crest is granted instead. Unlocking a Hunter
    ///                              crest while the Hunter Crest is still locked
    ///                              (Eva's upgrades, which would otherwise unlock
    ///                              the base crest as their previous version) is
    ///                              withheld and remembered for the chapel.
    ///  2. GetIsCrestUnlocked     - chapel FSMs use this check to decide whether
    ///                              they are already completed. For the starting
    ///                              crest it reports the recorded chapel state, so
    ///                              the chapel stays open until it is actually
    ///                              bound. Withheld Hunter upgrades are reported as
    ///                              received, so Eva's progression continues.
    ///  3. ShowToolCrestUIMsg     - no "crest obtained" popup for a withheld Hunter
    ///                              upgrade (the player does not receive it yet).
    ///  4. ToolCrestUIMsg.Setup   - the chapel's popup shows the granted Hunter
    ///                              crest, localized by the game itself.
    ///  5. ToolItemManager.AutoEquip - the chapel's follow-up equip switches to the
    ///                              granted Hunter crest, exactly like a vanilla
    ///                              chapel equips its newly bound crest; equipping
    ///                              a withheld (locked) Hunter crest is skipped. For
    ///                              a Cursed start this is also where the curse scene
    ///                              is recognised.
    ///
    /// ToolCrest.IsUnlocked itself is never patched: falsifying it broke every
    /// code path that scans for a visible crest, most notably the equipment
    /// restore during The Slab capture sequence.
    /// </summary>
    internal static class CrestHandoverPatches
    {
        /// <summary>Set while the mod itself unlocks the Hunter line, so the Unlock hook stays out of the way.</summary>
        private static bool grantingHunter;

        public static void Install(Harmony harmony)
        {
            Patch(harmony, "ToolCrest.Unlock",
                AccessTools.Method(typeof(ToolCrest), "Unlock", Type.EmptyTypes),
                prefix: "ToolCrestUnlock_Prefix");

            Patch(harmony, "GetIsCrestUnlocked.IsTrue",
                AccessTools.PropertyGetter(typeof(GetIsCrestUnlocked), "IsTrue"),
                postfix: "GetIsCrestUnlocked_Postfix");

            Patch(harmony, "ShowToolCrestUIMsg.OnEnter",
                AccessTools.Method(typeof(ShowToolCrestUIMsg), "OnEnter"),
                prefix: "ShowCrestMsg_Prefix");

            Patch(harmony, "ToolCrestUIMsg.Setup",
                AccessTools.Method(typeof(ToolCrestUIMsg), "Setup", new[] { typeof(ToolCrest) }),
                prefix: "CrestPopup_Prefix");

            Patch(harmony, "ToolItemManager.AutoEquip",
                AccessTools.Method(typeof(ToolItemManager), "AutoEquip",
                    new[] { typeof(ToolCrest), typeof(bool), typeof(bool) }),
                prefix: "AutoEquipCrest_Prefix");
        }

        private static void Patch(Harmony harmony, string label, MethodBase target,
            string prefix = null, string postfix = null)
        {
            try
            {
                if (target == null)
                {
                    CrestChoicePlugin.Log.LogError("Crest handover: patch target " + label + " not found");
                    return;
                }
                harmony.Patch(target,
                    prefix: prefix != null ? new HarmonyMethod(typeof(CrestHandoverPatches), prefix) : null,
                    postfix: postfix != null ? new HarmonyMethod(typeof(CrestHandoverPatches), postfix) : null);
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Crest handover: failed to patch " + label + ": " + e);
            }
        }

        // ------------------------------------------------------------------
        // State helpers
        // ------------------------------------------------------------------

        /// <summary>
        /// True for the crest whose acquisition hands the Hunter Crest over (Chapel
        /// and CurseEvent rules only; Cloakless is never "obtained").
        /// </summary>
        private static bool IsHandoverAnchor(ToolCrest crest)
        {
            if (crest == null)
            {
                return false;
            }
            HandoverKind kind = ModSession.Handover;
            if (kind != HandoverKind.Chapel && kind != HandoverKind.CurseEvent)
            {
                return false;
            }
            ToolCrest anchor = ModSession.HandoverAnchor;
            return anchor != null && crest == anchor;
        }

        /// <summary>True while a Cloakless start has not received a crest yet.</summary>
        private static bool IsCloaklessPhase()
        {
            return ModSession.Handover == HandoverKind.SlabRecovery && !ModSession.HandoverDone;
        }

        private static bool IsCloakless(ToolCrest crest)
        {
            return crest != null && crest.name == CrestRegistry.CloaklessCrestId;
        }

        /// <summary>
        /// True while the Hunter Crest has not been handed over yet: the base crest
        /// is locked and the handover has not happened.
        /// </summary>
        private static bool IsHunterWithheld()
        {
            if (!ModSession.IsActive || ModSession.HandoverDone)
            {
                return false;
            }
            ToolCrest hunter = CrestRegistry.GetHunterByRank(1);
            return hunter != null && !hunter.IsUnlocked;
        }

        /// <summary>True for a locked crest of the Hunter line while the Hunter Crest is withheld.</summary>
        private static bool IsWithheldHunterCrest(ToolCrest crest)
        {
            return crest != null && CrestRegistry.GetHunterRank(crest) > 0 && !crest.IsUnlocked && IsHunterWithheld();
        }

        /// <summary>Highest unlocked crest of the Hunter line, or null.</summary>
        private static ToolCrest HighestUnlockedHunter()
        {
            for (int rank = 3; rank >= 1; rank--)
            {
                ToolCrest crest = CrestRegistry.GetHunterByRank(rank);
                if (crest != null && crest.IsUnlocked)
                {
                    return crest;
                }
            }
            return null;
        }

        // ------------------------------------------------------------------
        // 1. ToolCrest.Unlock
        // ------------------------------------------------------------------

        private static bool ToolCrestUnlock_Prefix(ToolCrest __instance)
        {
            try
            {
                if (grantingHunter || __instance == null || !ModSession.IsActive)
                {
                    return true;
                }

                if (IsHandoverAnchor(__instance))
                {
                    return OnAnchorObtained(__instance);
                }

                if (IsWithheldHunterCrest(__instance))
                {
                    WithholdHunterCrest(__instance);
                    return false;
                }

                // Cloakless start: binding the first real crest ends the cloakless
                // phase. The crest itself is unlocked and equipped by the game as
                // usual; the Hunter Crest comes back alongside it.
                if (IsCloaklessPhase() && !__instance.IsUnlocked && !__instance.IsHidden &&
                    CrestRegistry.GetHunterRank(__instance) == 0)
                {
                    EndCloaklessPhase("first crest '" + __instance.name + "' obtained");
                }
                return true;
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error in ToolCrest.Unlock prefix: " + e);
                return true;
            }
        }

        /// <summary>
        /// The starting crest is being "obtained" - its chapel was bound (or, for the
        /// Cursed Crest, the curse scene equipped it). Grant the Hunter Crest instead,
        /// including any upgrade Eva granted in the meantime.
        /// </summary>
        private static bool OnAnchorObtained(ToolCrest anchor)
        {
            ModSession.MarkHandoverDone();

            ToolCrest granted = GrantHunterLine();
            if (granted != null)
            {
                CrestChoicePlugin.Log.LogInfo(
                    "Starting crest '" + anchor.name + "' obtained -> '" + granted.name + "' granted instead");

                // The Cursed Crest has no chapel. Granting the Hunter Crest in the
                // curse scene is fine, but the popup/equip must NOT be redirected or
                // the curse would not apply.
                if (ModSession.Handover == HandoverKind.Chapel)
                {
                    ModSession.PendingHandoverPopup = granted;
                    ModSession.PendingHandoverEquip = granted;
                }
            }
            else
            {
                CrestChoicePlugin.Log.LogInfo(
                    "Starting crest '" + anchor.name + "' obtained -> Hunter Crest was already unlocked, nothing granted");
            }

            // The player already owns the starting crest, so vanilla would return
            // right away. Only let it run if the crest was taken away by a scripted
            // event, so the game can hand it back.
            return !anchor.IsUnlocked;
        }

        /// <summary>
        /// Cursed start: hands the Hunter Crest over on saves that already went through
        /// the curse scene without receiving it (mod versions that waited for an
        /// unlock of the Cursed Crest, which the game never performs).
        /// </summary>
        public static void CompleteMissedCurseHandover(PlayerData playerData)
        {
            if (ModSession.Handover != HandoverKind.CurseEvent || ModSession.HandoverDone || !playerData.gainedCurse)
            {
                return;
            }
            ToolCrest anchor = ModSession.HandoverAnchor;
            if (anchor != null && CrestRegistry.GetHunterByRank(1) != null)
            {
                OnAnchorObtained(anchor);
            }
        }

        /// <summary>Cloakless start: Hornet has a crest again, the Hunter Crest returns.</summary>
        private static ToolCrest EndCloaklessPhase(string reason)
        {
            ModSession.MarkHandoverDone();
            ToolCrest granted = GrantHunterLine();
            CrestChoicePlugin.Log.LogInfo(
                "Cloakless start: " + reason + " -> Hunter Crest returned" +
                (granted != null ? " ('" + granted.name + "')" : " (was already unlocked)"));
            return granted;
        }

        /// <summary>
        /// Unlocks the Hunter Crest - or directly its stored upgrade, which unlocks
        /// the previous versions first, exactly like the vanilla upgrade path.
        /// Returns the highest Hunter crest now owned, or null when the Hunter
        /// Crest had already been unlocked before.
        /// </summary>
        private static ToolCrest GrantHunterLine()
        {
            ToolCrest hunter = CrestRegistry.GetHunterByRank(1);
            if (hunter == null)
            {
                CrestChoicePlugin.Log.LogError("Hunter Crest asset not available, cannot grant it");
                return null;
            }
            bool hunterWasLocked = !hunter.IsUnlocked;

            int storedRank = ModSession.StoredHunterUpgradeRank;
            ToolCrest target = storedRank > 1 ? CrestRegistry.GetHunterByRank(storedRank) : null;
            if (target == null)
            {
                target = hunter;
            }

            grantingHunter = true;
            try
            {
                if (!target.IsUnlocked)
                {
                    target.Unlock();
                }
                if (!hunter.IsUnlocked)
                {
                    hunter.Unlock(); // safety net, normally unlocked through the upgrade chain
                }
            }
            finally
            {
                grantingHunter = false;
            }

            if (storedRank > 1)
            {
                ModSession.ClearStoredHunterUpgrade();
                CrestChoicePlugin.Log.LogInfo("Stored Hunter upgrade '" + target.name + "' applied");
            }
            return hunterWasLocked ? HighestUnlockedHunter() : null;
        }

        /// <summary>
        /// A Hunter crest is being unlocked while the Hunter Crest is still withheld
        /// (Eva upgrades it regardless of whether the player owns it). Do not unlock
        /// anything; remember the upgrade so the chapel grants it later.
        /// </summary>
        private static void WithholdHunterCrest(ToolCrest crest)
        {
            int rank = CrestRegistry.GetHunterRank(crest);
            if (rank > 1 && rank > ModSession.StoredHunterUpgradeRank)
            {
                ModSession.StoreHunterUpgrade(crest);
                CrestChoicePlugin.Log.LogInfo(
                    "Hunter upgrade '" + crest.name + "' received before the Hunter Crest - " +
                    "stored, it will be applied when the chapel of the starting crest is bound");
            }
            else
            {
                CrestChoicePlugin.Log.LogInfo(
                    "Unlock of '" + crest.name + "' blocked - the Hunter Crest is granted by the chapel of the starting crest");
            }
        }

        // ------------------------------------------------------------------
        // 2. GetIsCrestUnlocked
        // ------------------------------------------------------------------

        /// <summary>
        /// World FSMs (chapel doors, memory gates, Eva) ask whether a crest is
        /// unlocked. For the starting crest the honest answer would be "yes" from
        /// minute one, which would lock its chapel and the boss inside; report the
        /// recorded chapel completion instead. Withheld Hunter upgrades count as
        /// received, so Eva does not offer the same upgrade again.
        /// </summary>
        private static void GetIsCrestUnlocked_Postfix(GetIsCrestUnlocked __instance, ref bool __result)
        {
            try
            {
                if (!ModSession.IsActive || __instance.Crest == null)
                {
                    return;
                }
                ToolCrest target = __instance.Crest.Value as ToolCrest;
                if (target == null)
                {
                    return;
                }
                if (IsHandoverAnchor(target))
                {
                    __result = ModSession.HandoverDone;
                    return;
                }
                if (!__result)
                {
                    int rank = CrestRegistry.GetHunterRank(target);
                    if (rank > 1 && rank <= ModSession.StoredHunterUpgradeRank)
                    {
                        __result = true;
                    }
                }
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error in GetIsCrestUnlocked postfix: " + e);
            }
        }

        // ------------------------------------------------------------------
        // 3. ShowToolCrestUIMsg.OnEnter
        // ------------------------------------------------------------------

        /// <summary>
        /// Skips the "crest obtained" popup for a withheld Hunter crest and finishes
        /// the action the same way the popup's end callback would.
        /// </summary>
        private static bool ShowCrestMsg_Prefix(ShowToolCrestUIMsg __instance)
        {
            try
            {
                if (!ModSession.IsActive || __instance.Crest == null)
                {
                    return true;
                }
                ToolCrest crest = __instance.Crest.Value as ToolCrest;
                if (!IsWithheldHunterCrest(crest))
                {
                    return true;
                }

                CrestChoicePlugin.Log.LogInfo("Popup for withheld '" + crest.name + "' skipped");
                if (__instance.FinishEvent != null)
                {
                    __instance.Fsm.Event(__instance.FinishEvent);
                }
                __instance.Finish();
                return false;
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error in ShowToolCrestUIMsg prefix: " + e);
                return true;
            }
        }

        // ------------------------------------------------------------------
        // 4. ToolCrestUIMsg.Setup
        // ------------------------------------------------------------------

        /// <summary>
        /// The chapel's "crest obtained" popup displays the granted Hunter crest.
        /// Swapping the argument lets the game render sprite, name and description
        /// itself - fully localized.
        /// </summary>
        private static void CrestPopup_Prefix(ref ToolCrest crest)
        {
            try
            {
                ToolCrest pending = ModSession.PendingHandoverPopup;
                if (pending == null || !IsHandoverAnchor(crest))
                {
                    return;
                }
                crest = pending;
                ModSession.PendingHandoverPopup = null;
                CrestChoicePlugin.Log.LogInfo("Crest popup redirected to '" + pending.name + "'");
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error in crest popup prefix: " + e);
            }
        }

        // ------------------------------------------------------------------
        // 5. ToolItemManager.AutoEquip
        // ------------------------------------------------------------------

        /// <summary>
        /// The chapel's permanent auto-equip of the starting crest becomes an equip
        /// of the granted Hunter crest. Permanently equipping a withheld (locked)
        /// Hunter crest is skipped - it would leave the save on a locked crest.
        /// For a Cloakless start, the game equipping Hornet's belongings back (The
        /// Slab) ends the cloakless phase. For a Cursed start, the curse scene
        /// equipping the Cursed Crest grants the Hunter Crest. Temporary equips (memory
        /// sequences) are never touched.
        /// </summary>
        private static bool AutoEquipCrest_Prefix(ref ToolCrest crest, bool markTemp)
        {
            try
            {
                if (!ModSession.IsActive || markTemp)
                {
                    return true;
                }

                if (IsCloaklessPhase())
                {
                    LeaveCloaklessByEquip(ref crest);
                }

                if (crest == null)
                {
                    return true;
                }

                if (IsWithheldHunterCrest(crest))
                {
                    CrestChoicePlugin.Log.LogInfo("Auto-equip of withheld '" + crest.name + "' skipped");
                    return false;
                }

                // Cursed start: the curse scene only equips the Cursed Crest.
                if (ModSession.Handover == HandoverKind.CurseEvent && !ModSession.HandoverDone &&
                    IsHandoverAnchor(crest))
                {
                    OnAnchorObtained(crest);
                    return true;
                }

                ToolCrest pending = ModSession.PendingHandoverEquip;
                if (pending != null && IsHandoverAnchor(crest))
                {
                    crest = pending;
                    ModSession.PendingHandoverEquip = null;
                    CrestChoicePlugin.Log.LogInfo("Chapel auto-equip redirected to '" + pending.name + "'");
                }
                return true;
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogError("Error in crest auto-equip prefix: " + e);
                return true;
            }
        }

        /// <summary>
        /// Cloakless start, Hornet still wears the Cloakless crest and the game
        /// permanently equips something else - in practice the equipment restore of
        /// The Slab. The Hunter Crest returns; if the game has nothing unlocked to
        /// restore (Hornet never owned a crest), she is equipped with it.
        /// </summary>
        private static void LeaveCloaklessByEquip(ref ToolCrest crest)
        {
            PlayerData playerData = PlayerData.instance;
            if (playerData == null || playerData.CurrentCrestID != CrestRegistry.CloaklessCrestId)
            {
                return;
            }

            // Same resolution order as ToolItemManager.AutoEquip for a null crest.
            ToolCrest target = crest;
            if (target == null)
            {
                target = ToolItemManager.GetCrestByName(playerData.PreviousCrestID);
            }
            if (target == null)
            {
                foreach (ToolCrest candidate in ToolItemManager.GetAllCrests())
                {
                    if (candidate != null && candidate.IsVisible)
                    {
                        target = candidate;
                        break;
                    }
                }
            }
            if (IsCloakless(target))
            {
                return; // re-equipping Cloakless (e.g. after a memory) - still cloakless
            }

            EndCloaklessPhase("belongings restored");

            if (target == null || !target.IsUnlocked)
            {
                ToolCrest hunter = HighestUnlockedHunter();
                if (hunter != null)
                {
                    CrestChoicePlugin.Log.LogInfo(
                        "Cloakless start: restoring '" + hunter.name + "' instead of " +
                        (target != null ? "locked '" + target.name + "'" : "nothing"));
                    crest = hunter;
                }
            }
        }
    }
}
