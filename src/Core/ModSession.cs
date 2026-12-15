namespace SilksongCrestChoice
{
    /// <summary>
    /// Runtime state of the currently played save.
    ///
    /// All Harmony patches are installed once at startup and stay inert unless
    /// this session says a mod-managed start is active. The session is refreshed
    /// whenever a save is loaded or a new game is started.
    /// </summary>
    internal static class ModSession
    {
        /// <summary>Save slot (1-4) of the running game, or 0 when unknown.</summary>
        public static int ActiveSlot { get; private set; }

        /// <summary>
        /// The starting option chosen for this save, or null for the vanilla start
        /// (plain Hunter Crest).
        /// </summary>
        public static CrestOption StartingCrest { get; private set; }

        /// <summary>
        /// Hunter crest granted by the chapel of the starting crest, waiting to replace
        /// the starting crest in the chapel's "crest obtained" popup. Cleared once
        /// consumed or when another save is loaded.
        /// </summary>
        public static ToolCrest PendingHandoverPopup { get; set; }

        /// <summary>
        /// Hunter crest granted by the chapel of the starting crest, waiting to replace
        /// the starting crest in the chapel's permanent auto-equip - mirroring what
        /// the vanilla chapel does with a newly bound crest. Cleared once consumed or
        /// when another save is loaded.
        /// </summary>
        public static ToolCrest PendingHandoverEquip { get; set; }

        /// <summary>
        /// Crest Hornet wore when she was captured, noted while the recovery script of
        /// The Slab is running (see <see cref="SlabRecoveryPatches"/>). Null otherwise.
        /// </summary>
        public static string PendingSlabRestore { get; set; }

        /// <summary>
        /// True when the running save withholds the Hunter Crest until a handover
        /// (every start except the Hunter line itself).
        /// </summary>
        public static bool IsActive
        {
            get { return StartingCrest != null && StartingCrest.Handover != HandoverKind.None; }
        }

        /// <summary>Handover rule of the running save (None when the mod is inactive).</summary>
        public static HandoverKind Handover
        {
            get { return IsActive ? StartingCrest.Handover : HandoverKind.None; }
        }

        /// <summary>
        /// True once the Hunter Crest has been handed over on this save (stored in
        /// the config as "SaveNChapelBound").
        /// </summary>
        public static bool HandoverDone
        {
            get { return CrestChoicePlugin.SlotConfig.GetChapelBound(ActiveSlot); }
        }

        public static void MarkHandoverDone()
        {
            CrestChoicePlugin.SlotConfig.SetChapelBound(ActiveSlot, true);
        }

        /// <summary>
        /// Rank (2 or 3) of the Hunter upgrade Eva granted before the Hunter Crest was
        /// obtained, or 0 when none is stored.
        /// </summary>
        public static int StoredHunterUpgradeRank
        {
            get
            {
                return CrestRegistry.GetHunterRankByName(
                    CrestChoicePlugin.SlotConfig.GetStoredHunterUpgrade(ActiveSlot));
            }
        }

        public static void StoreHunterUpgrade(ToolCrest upgrade)
        {
            CrestChoicePlugin.SlotConfig.SetStoredHunterUpgrade(ActiveSlot, upgrade != null ? upgrade.name : null);
        }

        public static void ClearStoredHunterUpgrade()
        {
            CrestChoicePlugin.SlotConfig.SetStoredHunterUpgrade(ActiveSlot, null);
        }

        /// <summary>
        /// The crest whose acquisition hands the Hunter Crest over (the base version
        /// of an evolved starting crest). Null when unavailable or inactive.
        /// </summary>
        public static ToolCrest HandoverAnchor
        {
            get { return IsActive ? StartingCrest.ResolveAnchor() : null; }
        }

        /// <summary>Reads the configuration for the given save slot and activates the session.</summary>
        public static void Activate(int slot)
        {
            ActiveSlot = slot;
            PendingHandoverPopup = null;
            PendingHandoverEquip = null;
            PendingSlabRestore = null;

            string crestId = CrestChoicePlugin.SlotConfig.GetCrestId(slot);
            StartingCrest = CrestRegistry.IsModCrest(crestId) ? CrestRegistry.GetById(crestId) : null;

            if (StartingCrest == null)
            {
                CrestChoicePlugin.Log.LogInfo("Session: slot " + slot + " uses the default Hunter crest, mod inactive");
            }
            else if (!IsActive)
            {
                CrestChoicePlugin.Log.LogInfo(
                    "Session: slot " + slot + " started with '" + StartingCrest.Id + "' (Hunter line, no handover)");
            }
            else
            {
                CrestChoicePlugin.Log.LogInfo(
                    "Session: slot " + slot + " uses starting crest '" + StartingCrest.Id +
                    "' (handover: " + StartingCrest.Handover + ", done: " + HandoverDone +
                    ", stored Hunter upgrade rank: " + StoredHunterUpgradeRank + ")");
            }
        }
    }
}
