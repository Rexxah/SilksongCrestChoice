using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Binds the crest menu prefab (CanvasCrestMod) and drives it.
    ///
    /// Prefab layout:
    ///   CrestMenu (Animator "Open")
    ///     CrestGrid/Card_N        Button + Animator ("On"/"Off"); child order = display order
    ///       Icon, CardTitle       visible on the card
    ///       CardDesc, CardInfo    hidden, data for the detail panel
    ///       Variants/Variant_N    hidden, each with Label, Icon and Desc
    ///     CrestDetail (Animator "Show"/"Next"/"Prev")
    ///       DetailBody/DetailIcon, DetailTitle, DetailDesc
    ///       DetailInfo
    ///       VariantSelector/VariantLabel, PrevVariant, NextVariant, VariantPips/Pip_N
    ///   Title, Back_Menu_Crest (Curs_Left/Curs_Right as highlight)
    ///
    /// Cards are recognised by their English CardTitle and variants by their
    /// English Label (see <see cref="CrestRegistry.Find"/>), never by index, so
    /// the prefab can be reordered freely. Tile colours and decorations are left
    /// to the Animators; this class only switches states.
    ///
    /// Mouse: hovering only highlights. A click selects a card (the detail
    /// panel follows it), a double click or a click on the detail panel starts
    /// the game. Variants change with the arrows, the pips, the variant label
    /// or the mouse wheel (see <see cref="CrestSelectionInput"/>).
    /// </summary>
    internal sealed class CrestMenuView
    {
        private const float CardFadeSeconds = 0.12f;
        private const string ChallengeCardTitle = "Challenge";

        private const float CardHoverScale = 1.05f;
        private const float DetailHoverScale = 1.02f;
        private const float DetailFrameHoverAlpha = 0.35f;
        private const float ArrowHoverScale = 1.25f;
        private const float ArrowHitPadding = 22f;
        private const float PipHoverScale = 1.35f;
        private const float PipHitPadding = 7f;
        private const float LabelHoverScale = 1.06f;

        private static readonly Color PipCurrent = new Color(1f, 1f, 1f, 1f);
        private static readonly Color PipOther = new Color(1f, 1f, 1f, 0.3f);

        private readonly Transform root;
        private readonly List<CrestCardEntry> cards = new List<CrestCardEntry>();
        private readonly List<Image> pips = new List<Image>();

        private RectTransform grid;
        private Animator detailAnimator;
        private Image detailIcon;
        private Text detailTitle;
        private Text detailDesc;
        private Text detailInfo;
        private GameObject variantSelector;
        private Text variantLabel;
        private GameObject backCursorLeft;
        private GameObject backCursorRight;

        /// <summary>
        /// Raised when the mouse confirms a crest (double click on a card, click
        /// on the detail panel); the screen persists the choice and starts the game.
        /// </summary>
        public event Action<CrestCardEntry> ChooseRequested;

        /// <summary>Raised when the back element is clicked.</summary>
        public event Action BackClicked;

        public CrestMenuView(Transform root)
        {
            this.root = root;
        }

        /// <summary>Active cards in display order.</summary>
        public IList<CrestCardEntry> Cards
        {
            get { return cards; }
        }

        /// <summary>The back element, or null when the prefab has none.</summary>
        public GameObject BackButton { get; private set; }

        /// <summary>The crest shown in the detail panel (hovered or selected card).</summary>
        public CrestCardEntry Current { get; private set; }

        /// <summary>True while the back element has the focus instead of a card.</summary>
        public bool BackFocused { get; private set; }

        // ------------------------------------------------------------------
        // Building
        // ------------------------------------------------------------------

        /// <summary>
        /// Reads cards, detail panel and back element from the prefab, localizes
        /// the texts and wires the events. Throws when the prefab does not have
        /// the expected structure, so the caller can fall back to a vanilla start.
        /// </summary>
        public void Build()
        {
            Transform gridTransform = FindDeep(root, "CrestGrid");
            Transform detail = FindDeep(root, "CrestDetail");
            if (gridTransform == null || detail == null)
            {
                throw new InvalidOperationException("Crest menu prefab is missing CrestGrid or CrestDetail");
            }
            grid = gridTransform as RectTransform;

            BindDetailPanel(detail);
            ReadCards(gridTransform);
            if (cards.Count == 0)
            {
                throw new InvalidOperationException("Crest menu prefab contains no usable crest card");
            }
            BindBackButton();
            Localize();
            WireEvents();

            // Position the cards now so navigation sees the real grid from frame one.
            if (grid != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(grid);
            }
        }

        private void BindDetailPanel(Transform detail)
        {
            detailAnimator = detail.GetComponent<Animator>();
            detailIcon = ComponentAt<Image>(detail, "DetailBody/DetailIcon");
            detailTitle = ComponentAt<Text>(detail, "DetailBody/DetailTitle");
            detailDesc = ComponentAt<Text>(detail, "DetailBody/DetailDesc");
            detailInfo = ComponentAt<Text>(detail, "DetailInfo");
            variantLabel = ComponentAt<Text>(detail, "VariantSelector/VariantLabel");

            Transform selector = detail.Find("VariantSelector");
            variantSelector = selector != null ? selector.gameObject : null;

            pips.Clear();
            Transform pipRoot = detail.Find("VariantSelector/VariantPips");
            if (pipRoot != null)
            {
                foreach (Transform pip in pipRoot)
                {
                    Image image = pip.GetComponent<Image>();
                    if (image != null)
                    {
                        pips.Add(image);
                    }
                }
            }
        }

        private void ReadCards(Transform gridTransform)
        {
            cards.Clear();
            foreach (Transform child in gridTransform)
            {
                if (!child.name.StartsWith("Card_", StringComparison.Ordinal))
                {
                    continue;
                }
                CrestCardEntry entry = ReadCard(child);
                if (entry == null)
                {
                    child.gameObject.SetActive(false);
                    continue;
                }
                cards.Add(entry);
            }
        }

        private static CrestCardEntry ReadCard(Transform card)
        {
            string title = TextAt(card, "CardTitle").Trim();
            CrestCardEntry entry = new CrestCardEntry
            {
                Root = card.gameObject,
                Animator = card.GetComponent<Animator>(),
                Title = title,
                Description = TextAt(card, "CardDesc"),
                Info = TextAt(card, "CardInfo"),
                Icon = SpriteAt(card, "Icon")
            };

            Transform variants = card.Find("Variants");
            if (variants != null && variants.childCount > 0)
            {
                foreach (Transform variant in variants)
                {
                    string label = TextAt(variant, "Label").Trim();
                    CrestOption option = CrestRegistry.Find(title, label);
                    if (!IsAvailable(option))
                    {
                        CrestChoicePlugin.Log.LogWarning(
                            "Crest menu: variant '" + label + "' of card '" + title + "' is not available, hidden");
                        continue;
                    }
                    entry.Variants.Add(new CrestVariant
                    {
                        Option = option,
                        Label = label,
                        Icon = SpriteAt(variant, "Icon"),
                        Description = TextAt(variant, "Desc")
                    });
                }
                if (entry.Variants.Count == 0)
                {
                    CrestChoicePlugin.Log.LogWarning("Crest menu: card '" + title + "' has no available variant, hidden");
                    return null;
                }
                return entry;
            }

            entry.Option = CrestRegistry.Find(title, null);
            if (!IsAvailable(entry.Option))
            {
                CrestChoicePlugin.Log.LogWarning("Crest menu: card '" + title + "' is not available, hidden");
                return null;
            }
            return entry;
        }

        /// <summary>Known option whose crest exists in the running game version.</summary>
        private static bool IsAvailable(CrestOption option)
        {
            return option != null && option.Resolve() != null;
        }

        private void BindBackButton()
        {
            Transform back = FindDeep(root, "Back_Menu_Crest");
            if (back == null)
            {
                CrestChoicePlugin.Log.LogWarning("Crest menu: Back_Menu_Crest not found, back is only available via Cancel");
                return;
            }
            BackButton = back.gameObject;
            Transform left = back.Find("Curs_Left");
            Transform right = back.Find("Curs_Right");
            backCursorLeft = left != null ? left.gameObject : null;
            backCursorRight = right != null ? right.gameObject : null;
            SetBackCursors(false);
        }

        private void WireEvents()
        {
            foreach (CrestCardEntry card in cards)
            {
                CrestCardEntry entry = card;
                // Hovering only highlights: if it moved the focus, every card the
                // pointer crosses on its way to the detail panel would take it over.
                AddHover(entry.Root, CardHoverScale);

                CrestMenuEvents events = entry.Root.AddComponent<CrestMenuEvents>();
                // Pad focus mirrored into the EventSystem, and the mouse press of the card's Button.
                events.Selected = () => FocusCard(entry);
                events.Clicked = clicks =>
                {
                    FocusCard(entry);
                    if (clicks >= 2)
                    {
                        RequestChoose(entry);
                    }
                };
            }

            if (BackButton != null)
            {
                CrestMenuEvents events = BackButton.AddComponent<CrestMenuEvents>();
                events.PointerEntered = () => SetBackCursors(true);
                events.PointerExited = () => SetBackCursors(BackFocused);
                events.Selected = FocusBack;
                events.Clicked = clicks =>
                {
                    if (BackClicked != null)
                    {
                        BackClicked();
                    }
                };
            }

            Transform detail = detailAnimator != null ? detailAnimator.transform : FindDeep(root, "CrestDetail");
            WireDetailBody(detail);
            WireArrow(detail, "VariantSelector/PrevVariant", -1);
            WireArrow(detail, "VariantSelector/NextVariant", 1);
            WireVariantLabel(detail);
            WirePips();
        }

        /// <summary>
        /// The upper part of the detail panel (icon, name, description) is one big
        /// confirm button for the crest shown in it.
        /// </summary>
        private void WireDetailBody(Transform detail)
        {
            Transform body = detail != null ? detail.Find("DetailBody") : null;
            if (body == null)
            {
                return;
            }

            // A transparent graphic makes the whole body area clickable, including
            // the gaps between icon, title and description.
            if (body.GetComponent<Graphic>() == null)
            {
                Image hitArea = body.gameObject.AddComponent<Image>();
                hitArea.color = new Color(0f, 0f, 0f, 0f);
                hitArea.raycastTarget = true;
            }

            Graphic frame = ComponentAt<Graphic>(detail, "Frame");
            AddHover(body.gameObject, DetailHoverScale, frame, DetailFrameHoverAlpha);

            CrestMenuEvents events = body.gameObject.AddComponent<CrestMenuEvents>();
            events.Clicked = clicks => RequestChoose(Current);
        }

        private void WireArrow(Transform detail, string path, int step)
        {
            Button button = ComponentAt<Button>(detail, path);
            if (button == null)
            {
                return;
            }
            ExpandHitArea(button.targetGraphic, ArrowHitPadding);
            AddHover(button.gameObject, ArrowHoverScale);
            button.onClick.AddListener(() =>
            {
                ChangeVariant(step);
                // Give the selection back to the card, so pad navigation continues there.
                FocusCard(Current);
            });
        }

        /// <summary>Clicking the variant name switches to the next variant.</summary>
        private void WireVariantLabel(Transform detail)
        {
            if (variantLabel == null)
            {
                return;
            }
            variantLabel.raycastTarget = true;
            AddHover(variantLabel.gameObject, LabelHoverScale);
            CrestMenuEvents events = variantLabel.gameObject.AddComponent<CrestMenuEvents>();
            events.Clicked = clicks =>
            {
                ChangeVariant(1);
                FocusCard(Current);
            };
        }

        /// <summary>Clicking a pip jumps straight to that variant.</summary>
        private void WirePips()
        {
            for (int i = 0; i < pips.Count; i++)
            {
                int index = i;
                Image pip = pips[i];
                pip.raycastTarget = true;
                ExpandHitArea(pip, PipHitPadding);
                AddHover(pip.gameObject, PipHoverScale);
                CrestMenuEvents events = pip.gameObject.AddComponent<CrestMenuEvents>();
                events.Clicked = clicks =>
                {
                    SetVariant(index);
                    FocusCard(Current);
                };
            }
        }

        private void RequestChoose(CrestCardEntry entry)
        {
            if (entry != null && ChooseRequested != null)
            {
                ChooseRequested(entry);
            }
        }

        private static void AddHover(GameObject target, float scale, Graphic highlight = null, float highlightAlpha = 0f)
        {
            CrestHoverEffect hover = target.AddComponent<CrestHoverEffect>();
            hover.Setup(scale, highlight, highlightAlpha);
        }

        /// <summary>Makes a small control easier to hit without changing how it looks.</summary>
        private static void ExpandHitArea(Graphic graphic, float padding)
        {
            if (graphic != null)
            {
                graphic.raycastPadding = new Vector4(-padding, -padding, -padding, -padding);
            }
        }

        // ------------------------------------------------------------------
        // Localization
        // ------------------------------------------------------------------

        /// <summary>
        /// Replaces the English texts baked into the prefab. Crest names and
        /// descriptions come from the game's own sheets, everything else from
        /// <see cref="ModText"/>. In English the prefab texts are kept as designed.
        /// </summary>
        private void Localize()
        {
            if (GameLocalization.CurrentLanguageCode() == "EN")
            {
                return;
            }
            try
            {
                foreach (CrestCardEntry card in cards)
                {
                    LocalizeCard(card);
                }

                Transform title = root.Find("Title");
                SetText(title, ModText.Get(ModTextKey.Title));

                Transform backText = BackButton != null ? BackButton.transform.Find("TextButton_Crest") : null;
                SetText(backText, Prefer(GameLocalization.MenuBack(), ModText.Get(ModTextKey.Back)));
            }
            catch (Exception e)
            {
                CrestChoicePlugin.Log.LogWarning("Crest menu localization skipped: " + e.Message);
            }
        }

        private static void LocalizeCard(CrestCardEntry card)
        {
            bool challenge = string.Equals(card.Title, ChallengeCardTitle, StringComparison.OrdinalIgnoreCase);
            CrestOption first = card.HasVariants ? card.Variants[0].Option : card.Option;
            ToolCrest crest = first.Resolve();

            card.Title = Prefer(
                challenge ? ModText.Get(ModTextKey.Challenge) : GameLocalization.CrestDisplayName(crest), card.Title);
            card.Description = Prefer(
                challenge ? ModText.Get(ModTextKey.ChallengeDescription) : GameLocalization.CrestDescription(crest),
                card.Description);

            foreach (CrestVariant variant in card.Variants)
            {
                variant.Label = Prefer(TranslateVariantLabel(variant.Label), variant.Label);
                variant.Description = Prefer(VariantDescription(variant.Option), variant.Description);
            }

            SetText(card.Root.transform.Find("CardTitle"), card.Title);
        }

        private static string TranslateVariantLabel(string englishLabel)
        {
            switch ((englishLabel ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "normal": return ModText.Get(ModTextKey.VariantNormal);
                case "evolution 1": return ModText.Get(ModTextKey.VariantEvolution1);
                case "evolution 2": return ModText.Get(ModTextKey.VariantEvolution2);
                case "cursed": return ModText.Get(ModTextKey.VariantCursed);
                case "cloakless": return ModText.Get(ModTextKey.VariantCloakless);
                default: return null;
            }
        }

        private static string VariantDescription(CrestOption option)
        {
            if (option.Handover == HandoverKind.CurseEvent)
            {
                return ModText.Get(ModTextKey.CursedFlavor);
            }
            if (option.Handover == HandoverKind.SlabRecovery)
            {
                return ModText.Get(ModTextKey.CloaklessFlavor);
            }
            return GameLocalization.CrestDescription(option.Resolve());
        }

        private static string Prefer(string localized, string fallback)
        {
            return string.IsNullOrEmpty(localized) ? fallback : localized;
        }

        // ------------------------------------------------------------------
        // Focus, variants and the detail panel
        // ------------------------------------------------------------------

        /// <summary>
        /// Shows the menu with the card of the given option selected (its variant
        /// pre-selected), or the first card when the option is not on the menu.
        /// </summary>
        public void Open(string initialOptionId)
        {
            CrestOption initialOption = CrestRegistry.GetById(initialOptionId);
            CrestCardEntry initial = null;
            foreach (CrestCardEntry card in cards)
            {
                int index = card.IndexOf(initialOption);
                card.VariantIndex = index > 0 ? index : 0;
                if (index >= 0 && initial == null)
                {
                    initial = card;
                }
            }
            if (initial == null)
            {
                initial = cards[0];
            }

            foreach (CrestCardEntry card in cards)
            {
                if (card != initial)
                {
                    PlayInstant(card.Animator, "Off");
                }
            }
            FocusCard(initial);
        }

        /// <summary>Makes the card the current crest: tile animation, detail panel, selection.</summary>
        public void FocusCard(CrestCardEntry entry)
        {
            if (entry == null)
            {
                return;
            }
            bool changed = entry != Current;

            if (BackFocused)
            {
                BackFocused = false;
                SetBackCursors(false);
                if (!changed)
                {
                    CrossFade(entry.Animator, "On");
                }
            }

            if (changed)
            {
                if (Current != null)
                {
                    CrossFade(Current.Animator, "Off");
                }
                Current = entry;
                CrossFade(entry.Animator, "On");
                FillDetail();
                PlayDetail("Show");
            }

            SelectInEventSystem(entry.Root);
        }

        /// <summary>Moves the focus to the back element. The detail panel keeps the last crest.</summary>
        public void FocusBack()
        {
            if (BackFocused || BackButton == null)
            {
                return;
            }
            BackFocused = true;
            SetBackCursors(true);
            if (Current != null)
            {
                CrossFade(Current.Animator, "Off");
            }
            SelectInEventSystem(BackButton);
        }

        /// <summary>Moves the focus to a card root or the back element.</summary>
        public void Focus(GameObject element)
        {
            if (element == null)
            {
                return;
            }
            if (element == BackButton)
            {
                FocusBack();
                return;
            }
            foreach (CrestCardEntry card in cards)
            {
                if (card.Root == element)
                {
                    FocusCard(card);
                    return;
                }
            }
        }

        /// <summary>The focused element: the back element or the current card.</summary>
        public GameObject FocusedElement
        {
            get
            {
                if (BackFocused)
                {
                    return BackButton;
                }
                return Current != null ? Current.Root : null;
            }
        }

        /// <summary>Switches the variant of the current crest (with wrap-around).</summary>
        public void ChangeVariant(int step)
        {
            CrestCardEntry card = Current;
            if (card == null || !card.HasVariantSelector || step == 0)
            {
                return;
            }
            int count = card.Variants.Count;
            card.VariantIndex = ((card.VariantIndex + step) % count + count) % count;
            FillDetail();
            PlayDetail(step > 0 ? "Next" : "Prev");
        }

        /// <summary>Switches the current crest to the variant with the given index.</summary>
        public void SetVariant(int index)
        {
            CrestCardEntry card = Current;
            if (card == null || !card.HasVariantSelector || index < 0 || index >= card.Variants.Count ||
                index == card.VariantIndex)
            {
                return;
            }
            bool forward = index > card.VariantIndex;
            card.VariantIndex = index;
            FillDetail();
            PlayDetail(forward ? "Next" : "Prev");
        }

        private void FillDetail()
        {
            CrestCardEntry card = Current;
            if (card == null)
            {
                return;
            }
            CrestVariant variant = card.CurrentVariant;

            Sprite icon = variant != null ? variant.Icon : card.Icon;
            if (detailIcon != null)
            {
                detailIcon.sprite = icon;
                // Only Cloakless has no sprite; the column then re-centres itself.
                detailIcon.gameObject.SetActive(icon != null);
            }

            if (detailTitle != null)
            {
                detailTitle.text = card.Title;
            }
            if (detailDesc != null)
            {
                detailDesc.text = variant != null && !string.IsNullOrEmpty(variant.Description)
                    ? variant.Description
                    : card.Description;
            }

            if (detailInfo != null)
            {
                bool showInfo = !card.HasVariants && !string.IsNullOrEmpty(card.Info);
                detailInfo.text = card.Info;
                detailInfo.gameObject.SetActive(showInfo);
            }

            bool selector = card.HasVariantSelector;
            if (variantSelector != null)
            {
                variantSelector.SetActive(selector);
            }
            if (selector)
            {
                if (variantLabel != null)
                {
                    variantLabel.text = variant.Label;
                }
                for (int i = 0; i < pips.Count; i++)
                {
                    pips[i].gameObject.SetActive(i < card.Variants.Count);
                    pips[i].color = i == card.VariantIndex ? PipCurrent : PipOther;
                }
            }
        }

        private void PlayDetail(string state)
        {
            if (detailAnimator != null && detailAnimator.isActiveAndEnabled)
            {
                detailAnimator.Play(state, 0, 0f);
            }
        }

        private static void CrossFade(Animator animator, string state)
        {
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.CrossFadeInFixedTime(state, CardFadeSeconds);
            }
        }

        private static void PlayInstant(Animator animator, string state)
        {
            if (animator != null && animator.isActiveAndEnabled)
            {
                animator.Play(state, 0, 1f);
            }
        }

        private void SetBackCursors(bool visible)
        {
            if (backCursorLeft != null)
            {
                backCursorLeft.SetActive(visible);
            }
            if (backCursorRight != null)
            {
                backCursorRight.SetActive(visible);
            }
        }

        /// <summary>Mirrors the focus into the game's EventSystem (the prefab has none of its own).</summary>
        private static void SelectInEventSystem(GameObject target)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null || target == null || eventSystem.alreadySelecting ||
                eventSystem.currentSelectedGameObject == target)
            {
                return;
            }
            eventSystem.SetSelectedGameObject(target);
        }

        // ------------------------------------------------------------------
        // Hierarchy helpers
        // ------------------------------------------------------------------

        public static Transform FindDeep(Transform parent, string name)
        {
            if (parent == null)
            {
                return null;
            }
            foreach (Transform child in parent)
            {
                if (child.name == name)
                {
                    return child;
                }
                Transform found = FindDeep(child, name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        private static T ComponentAt<T>(Transform parent, string path) where T : Component
        {
            Transform target = parent != null ? parent.Find(path) : null;
            return target != null ? target.GetComponent<T>() : null;
        }

        private static string TextAt(Transform parent, string path)
        {
            Text text = ComponentAt<Text>(parent, path);
            return text != null && text.text != null ? text.text : string.Empty;
        }

        /// <summary>
        /// The sprite of an Image, or null when the Image is missing or empty. Whether
        /// the Image is enabled or active says nothing here: the Variants container is
        /// hidden and only holds data.
        /// </summary>
        private static Sprite SpriteAt(Transform parent, string path)
        {
            Image image = ComponentAt<Image>(parent, path);
            return image != null ? image.sprite : null;
        }

        private static void SetText(Transform target, string value)
        {
            if (target == null || string.IsNullOrEmpty(value))
            {
                return;
            }
            Text text = target.GetComponent<Text>();
            if (text != null)
            {
                text.text = value;
            }
        }
    }
}
