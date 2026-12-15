using System.Collections.Generic;
using UnityEngine;

namespace SilksongCrestChoice
{
    /// <summary>One selectable starting option inside a card: a crest or one of its evolutions.</summary>
    internal sealed class CrestVariant
    {
        public CrestOption Option;

        /// <summary>Label shown in the variant selector (localized).</summary>
        public string Label;

        /// <summary>Icon for the detail panel, or null when the variant has none.</summary>
        public Sprite Icon;

        /// <summary>Description for the detail panel (localized); empty falls back to the card's.</summary>
        public string Description;
    }

    /// <summary>
    /// A card of the crest grid: its GameObject plus the data read from the
    /// prefab (title, description, info, icon, variants).
    /// </summary>
    internal sealed class CrestCardEntry
    {
        public GameObject Root;
        public Animator Animator;

        public string Title;
        public string Description;
        public string Info;
        public Sprite Icon;

        /// <summary>The option of a card without variants.</summary>
        public CrestOption Option;

        /// <summary>Variants in display order (empty for a card without variants).</summary>
        public readonly List<CrestVariant> Variants = new List<CrestVariant>();

        /// <summary>Index of the variant currently shown for this card.</summary>
        public int VariantIndex;

        public bool HasVariants
        {
            get { return Variants.Count > 0; }
        }

        /// <summary>The variant selector is only shown when there is something to switch between.</summary>
        public bool HasVariantSelector
        {
            get { return Variants.Count >= 2; }
        }

        public CrestVariant CurrentVariant
        {
            get { return HasVariants ? Variants[VariantIndex] : null; }
        }

        /// <summary>The option that is started when this card is chosen.</summary>
        public CrestOption CurrentOption
        {
            get { return HasVariants ? Variants[VariantIndex].Option : Option; }
        }

        /// <summary>Variant index of the given option on this card, 0 for a card without variants, or -1.</summary>
        public int IndexOf(CrestOption option)
        {
            if (option == null)
            {
                return -1;
            }
            if (!HasVariants)
            {
                return Option == option ? 0 : -1;
            }
            for (int i = 0; i < Variants.Count; i++)
            {
                if (Variants[i].Option == option)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
