using BepInEx.Configuration;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Per save-slot persistent mod state, stored in the BepInEx config file.
    ///
    /// For every slot the mod remembers:
    ///  - which crest the player chose when the save was created
    ///    (key "SaveN", kept identical to older mod versions for compatibility),
    ///  - whether the Hunter Crest has already been handed over (key
    ///    "SaveNChapelBound", named after the most common case: the chapel of the
    ///    starting crest was bound). This drives the "chapel grants the Hunter
    ///    Crest instead" swap without falsifying any in-game unlock state, and
    ///  - the Hunter Crest upgrade Eva granted while the Hunter Crest was still
    ///    locked (key "SaveNStoredHunterUpgrade"). It is applied together with the
    ///    Hunter Crest once the chapel is bound.
    /// </summary>
    internal sealed class SlotConfig
    {
        public const int SlotCount = 4;
        private const string Section = "SaveSlots";

        private readonly ConfigFile file;
        private readonly ConfigEntry<string>[] crestEntries = new ConfigEntry<string>[SlotCount];
        private readonly ConfigEntry<bool>[] chapelBoundEntries = new ConfigEntry<bool>[SlotCount];
        private readonly ConfigEntry<string>[] storedUpgradeEntries = new ConfigEntry<string>[SlotCount];

        public SlotConfig(ConfigFile file)
        {
            this.file = file;
            for (int slot = 1; slot <= SlotCount; slot++)
            {
                crestEntries[slot - 1] = file.Bind(
                    Section,
                    "Save" + slot,
                    CrestRegistry.DefaultCrestId,
                    "Starting crest for save slot " + slot + ". Valid values: " + CrestRegistry.ValidIdList);

                chapelBoundEntries[slot - 1] = file.Bind(
                    Section,
                    "Save" + slot + "ChapelBound",
                    false,
                    "Managed by the mod. True once the Hunter Crest was handed over on slot " + slot +
                    " (chapel of the starting crest bound, curse scene for Cursed, first crest for Cloakless).");

                storedUpgradeEntries[slot - 1] = file.Bind(
                    Section,
                    "Save" + slot + "StoredHunterUpgrade",
                    string.Empty,
                    "Managed by the mod. Hunter Crest upgrade (Hunter_v2 / Hunter_v3) received from Eva on slot " +
                    slot + " before the Hunter Crest itself was obtained. Applied together with the Hunter Crest.");
            }
        }

        private static bool IsValidSlot(int slot)
        {
            return slot >= 1 && slot <= SlotCount;
        }

        public string GetCrestId(int slot)
        {
            if (!IsValidSlot(slot))
            {
                return CrestRegistry.DefaultCrestId;
            }
            CrestOption option = CrestRegistry.GetById(crestEntries[slot - 1].Value);
            return option != null ? option.Id : CrestRegistry.DefaultCrestId;
        }

        /// <summary>
        /// Stores the crest chosen for a slot. Called when the player confirms a card
        /// on the selection screen, i.e. when a fresh save is being created, so all
        /// progress tracked for that slot is reset as well.
        /// </summary>
        public void SetCrestId(int slot, string crestId)
        {
            if (!IsValidSlot(slot))
            {
                CrestChoicePlugin.Log.LogError("Cannot store crest choice: invalid save slot " + slot);
                return;
            }
            crestEntries[slot - 1].Value = crestId;
            chapelBoundEntries[slot - 1].Value = false;
            storedUpgradeEntries[slot - 1].Value = string.Empty;
            file.Save();
        }

        public bool GetChapelBound(int slot)
        {
            return IsValidSlot(slot) && chapelBoundEntries[slot - 1].Value;
        }

        public void SetChapelBound(int slot, bool value)
        {
            if (!IsValidSlot(slot))
            {
                return;
            }
            chapelBoundEntries[slot - 1].Value = value;
            file.Save();
        }

        /// <summary>Asset name of the stored Hunter upgrade ("Hunter_v2", "Hunter_v3"), or empty.</summary>
        public string GetStoredHunterUpgrade(int slot)
        {
            return IsValidSlot(slot) ? storedUpgradeEntries[slot - 1].Value ?? string.Empty : string.Empty;
        }

        public void SetStoredHunterUpgrade(int slot, string crestName)
        {
            if (!IsValidSlot(slot))
            {
                return;
            }
            storedUpgradeEntries[slot - 1].Value = crestName ?? string.Empty;
            file.Save();
        }
    }
}
