using System;
using GlobalSettings;

namespace SilksongCrestChoice
{
    /// <summary>
    /// How the Hunter Crest reaches a player who did not start with it.
    /// </summary>
    internal enum HandoverKind
    {
        /// <summary>The start keeps the Hunter Crest (Hunter and its evolutions): no handover at all.</summary>
        None,

        /// <summary>The chapel (acquisition point) of the starting crest grants the Hunter Crest instead.</summary>
        Chapel,

        /// <summary>Cursed Crest: no chapel, the scripted curse scene in Shellwood grants the Hunter Crest.</summary>
        CurseEvent,

        /// <summary>Cloakless: Hornet reclaims her belongings - and the Hunter Crest - at The Slab.</summary>
        SlabRecovery
    }

    /// <summary>
    /// One starting option of the selection screen: a crest, or a variant
    /// (evolution) of a crest.
    /// </summary>
    internal sealed class CrestOption
    {
        /// <summary>Value stored in the config (SaveN). Matches the game's crest asset name.</summary>
        public readonly string Id;

        /// <summary>English CardTitle of the card that offers this option in the UI bundle.</summary>
        public readonly string CardTitle;

        /// <summary>English Label of the variant on that card, or null when the card has no variants.</summary>
        public readonly string VariantLabel;

        public readonly HandoverKind Handover;

        /// <summary>
        /// Crest IDs marked as unlocked in a fresh save: the crest itself plus, for an
        /// evolution, every earlier version (the same state ToolCrest.Unlock creates
        /// for an upgrade). Empty for Cloakless, which the game never unlocks.
        /// </summary>
        public readonly string[] UnlockedAtStart;

        private readonly Func<ToolCrest> resolver;
        private readonly Func<ToolCrest> anchorResolver;

        public CrestOption(string id, string cardTitle, string variantLabel, HandoverKind handover,
            Func<ToolCrest> resolver, Func<ToolCrest> anchorResolver = null, string[] unlockedAtStart = null)
        {
            Id = id;
            CardTitle = cardTitle;
            VariantLabel = variantLabel;
            Handover = handover;
            UnlockedAtStart = unlockedAtStart ?? new[] { id };
            this.resolver = resolver;
            this.anchorResolver = anchorResolver ?? resolver;
        }

        /// <summary>The crest the player wears when the game starts. Null when unavailable.</summary>
        public ToolCrest Resolve()
        {
            return SafeResolve(resolver);
        }

        /// <summary>
        /// The crest whose acquisition triggers the Hunter handover - the base
        /// version for an evolved starting crest. Null when unavailable.
        /// </summary>
        public ToolCrest ResolveAnchor()
        {
            return SafeResolve(anchorResolver);
        }

        private static ToolCrest SafeResolve(Func<ToolCrest> function)
        {
            try
            {
                return function();
            }
            catch (Exception)
            {
                return null; // game globals not loaded yet
            }
        }

        public override string ToString()
        {
            return Id;
        }
    }

    /// <summary>
    /// Static catalogue of all starting options and helpers to translate between
    /// config values, selection cards and ToolCrest assets.
    /// </summary>
    internal static class CrestRegistry
    {
        /// <summary>The vanilla start. Selecting it disables all mod behaviour.</summary>
        public const string DefaultCrestId = "Hunter";

        /// <summary>Hidden crest the game uses during The Slab capture; also a starting option.</summary>
        public const string CloaklessCrestId = "Cloakless";

        /// <summary>Hidden crest of the curse scene; the game equips it without ever unlocking it.</summary>
        public const string CursedCrestId = "Cursed";

        public const string SeafarerUpgradeId = "Seafarer_v2";

        public static readonly CrestOption[] Options =
        {
            new CrestOption("Hunter",      "Hunter",    "Normal",      HandoverKind.None, () => Gameplay.HunterCrest),
            new CrestOption("Hunter_v2",   "Hunter",    "Evolution 1", HandoverKind.None, () => Gameplay.HunterCrest2,
                unlockedAtStart: new[] { "Hunter", "Hunter_v2" }),
            new CrestOption("Hunter_v3",   "Hunter",    "Evolution 2", HandoverKind.None, () => Gameplay.HunterCrest3,
                unlockedAtStart: new[] { "Hunter", "Hunter_v2", "Hunter_v3" }),
            new CrestOption("Reaper",      "Reaper",    null,          HandoverKind.Chapel, () => Gameplay.ReaperCrest),
            new CrestOption("Wanderer",    "Wanderer",  null,          HandoverKind.Chapel, () => Gameplay.WandererCrest),
            new CrestOption("Warrior",     "Beast",     null,          HandoverKind.Chapel, () => Gameplay.WarriorCrest),
            new CrestOption("Witch",       "Witch",     null,          HandoverKind.Chapel, () => Gameplay.WitchCrest),
            new CrestOption("Spell",       "Shaman",    null,          HandoverKind.Chapel, () => Gameplay.SpellCrest),
            new CrestOption("Toolmaster",  "Architect", null,          HandoverKind.Chapel, () => Gameplay.ToolmasterCrest),
            new CrestOption("Seafarer",    "Seafarer",  "Normal",      HandoverKind.Chapel, () => Gameplay.SeafarerV1Crest),
            new CrestOption(SeafarerUpgradeId, "Seafarer", "Evolution 1", HandoverKind.Chapel,
                () => Gameplay.SeafarerV2Crest, () => Gameplay.SeafarerV1Crest,
                new[] { "Seafarer", SeafarerUpgradeId }),
            new CrestOption(CursedCrestId, "Challenge", "Cursed",      HandoverKind.CurseEvent, () => Gameplay.CursedCrest),
            new CrestOption(CloaklessCrestId, "Challenge", "Cloakless", HandoverKind.SlabRecovery, () => Gameplay.CloaklessCrest,
                unlockedAtStart: new string[0]),
        };

        /// <summary>Comma separated list of valid config values, for config descriptions.</summary>
        public static string ValidIdList
        {
            get
            {
                string[] ids = new string[Options.Length];
                for (int i = 0; i < Options.Length; i++)
                {
                    ids[i] = Options[i].Id;
                }
                return string.Join(", ", ids);
            }
        }

        public static CrestOption GetById(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }
            foreach (CrestOption option in Options)
            {
                if (string.Equals(option.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return option;
                }
            }
            return null;
        }

        /// <summary>
        /// Finds the option offered by a card of the UI bundle, by the card's English
        /// title and (for cards with variants) the variant's English label.
        /// </summary>
        public static CrestOption Find(string cardTitle, string variantLabel)
        {
            if (string.IsNullOrEmpty(cardTitle))
            {
                return null;
            }
            foreach (CrestOption option in Options)
            {
                if (!string.Equals(option.CardTitle, cardTitle.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (variantLabel == null || option.VariantLabel == null ||
                    string.Equals(option.VariantLabel, variantLabel.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return option;
                }
            }
            return null;
        }

        /// <summary>True when the ID names an option other than the vanilla Hunter start.</summary>
        public static bool IsModCrest(string id)
        {
            CrestOption option = GetById(id);
            return option != null && !string.Equals(option.Id, DefaultCrestId, StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------------
        // Hunter Crest upgrade line (Hunter -> Hunter_v2 -> Hunter_v3, Eva)
        // ------------------------------------------------------------------

        /// <summary>
        /// Position of a crest in the Hunter upgrade line: 1 = Hunter,
        /// 2 = first upgrade, 3 = second upgrade, 0 = not a Hunter crest.
        /// </summary>
        public static int GetHunterRank(ToolCrest crest)
        {
            if (crest == null)
            {
                return 0;
            }
            for (int rank = 1; rank <= 3; rank++)
            {
                if (crest == GetHunterByRank(rank))
                {
                    return rank;
                }
            }
            return 0;
        }

        /// <summary>Hunter crest of the given rank (1-3), or null.</summary>
        public static ToolCrest GetHunterByRank(int rank)
        {
            try
            {
                switch (rank)
                {
                    case 1: return Gameplay.HunterCrest;
                    case 2: return Gameplay.HunterCrest2;
                    case 3: return Gameplay.HunterCrest3;
                    default: return null;
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Rank of the Hunter crest with the given asset name (e.g. "Hunter_v2"), or 0.</summary>
        public static int GetHunterRankByName(string crestName)
        {
            if (string.IsNullOrEmpty(crestName))
            {
                return 0;
            }
            for (int rank = 1; rank <= 3; rank++)
            {
                ToolCrest crest = GetHunterByRank(rank);
                if (crest != null && crest.name == crestName)
                {
                    return rank;
                }
            }
            return 0;
        }
    }
}
