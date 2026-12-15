# Changelog

## 3.0.0

New selection screen, crest evolutions and the Cloakless start.

### Added

- **New selection screen** (new `crest_bundle`): a 3 × 3 grid of crest tiles
  with animated focus and a detail panel showing the large crest icon, its
  name and description, and a variant selector with page pips.
- **Crest variants:** the Hunter Crest can be started as Normal, Evolution 1
  or Evolution 2, the Seafarer Crest as Normal or Evolution 1. Switch variants
  with LB / RB (the game's pane-switch buttons), Q / E, the mouse wheel, the
  on-screen arrows, the pips or a click on the variant name.
- **Mouse controls:** a click selects a card, a click on the large detail
  panel (or a double click on the card) starts the game. Hovering only
  highlights, so moving the mouse to the panel no longer changes the
  selection on the way. Cards, the panel and the variant controls highlight
  under the cursor, and the small variant arrows have a larger click area.
- **Challenge card** with two starts: **Cursed** (moved here from its own card)
  and the new **Cloakless** start - Hornet without crest, cloak and needle, as
  in The Slab. The Hunter Crest returns when she gets her first crest at a
  chapel or reclaims her belongings at The Slab.
- Config: new valid values `Hunter_v2`, `Hunter_v3`, `Seafarer_v2` and
  `Cloakless` for `SaveN`.

### Changed

- Cards and variants are identified by their English title and label in the
  prefab, not by position, so the prefab can be reordered freely. Cards and
  variants whose crest the running game does not have are hidden.
- All nine cards now come from the bundle; the runtime-generated Seafarer card
  and its custom layout code are gone. The tile animations (focus, detail
  panel, variant change) are driven by the prefab's Animators.
- The menu opens on the crest and variant saved for the slot.
- Mouse input runs through the game's own EventSystem (the prefab has none);
  controller and keyboard navigation are handled by the mod, and the game's
  menu navigation is paused while the screen is open. Menu actions triggered
  by a mouse button are ignored, like in the game's own menus, so a click
  (bound to Attack, which cancels on keyboard) no longer leaves the screen.
- Evolved crests use the game's own localized descriptions; the "Back" label
  comes from the game's main menu sheet; the Cursed and Cloakless texts use
  Hornet's official lines from the game in every language.
- Hunter Crest evolutions start without any handover (the Hunter Crest is
  owned from the start). Seafarer Evolution 1 starts with both Seafarer
  versions unlocked and the game's "Seafarer upgraded" flag set; obtaining
  the Seafarer Crest in the game grants the Hunter Crest, as for Normal.
- Bell Beast access (Bone_05) now also covers the Cloakless start.
- Build: new reference `libs/UnityEngine.AnimationModule.dll`.

### Fixed

- **The Slab always returned the Hunter Crest:** the game's recovery script
  forgets which crest Hornet was captured with and equips the first crest in
  the game's list, which is the Hunter Crest as soon as it is owned. Saves with
  a mod start now get the crest worn at capture back.
- **Curse lifted by the save repair** (since 2.3.0): the game equips the Cursed
  Crest without ever unlocking it. The repair took this for a broken save and
  switched back to the previous crest on the save right after the curse scene,
  which also cut off the Belltown doctor's quest and the Witch Crest. The
  Cursed Crest is now left alone.
- **Cursed start without the Hunter Crest:** the handover waited for an unlock
  of the Cursed Crest that never happens. The Hunter Crest is now granted when
  the curse scene equips the Cursed Crest; saves that are already past the
  scene receive it on load.

### Removed

- `CrestCard` and `CrestCardLayout` (replaced by `CrestMenuView`,
  `CrestMenuModel`, `CrestMenuEvents` and `CrestHoverEffect`).

## 2.4.0

Update for the Sea of Sorrow game version.

### Added

- **Seafarer Crest** (Sea of Sorrow) as a ninth starting Crest. Its selection
  card is generated at runtime from the game's own data (crest sprite,
  localized name and description); the cards are laid out in rows of 5 + 4 with
  equal widths, and card texts shrink to fit long translations. When the
  running game has no Seafarer Crest, its card is not shown.

### Fixed

- **Hunter Crest unlocked through Eva's upgrade:** upgrading the Hunter Crest
  unlocks its previous version first, so Eva handed out the base Hunter Crest
  before the chapel of the starting Crest was bound. While the Hunter Crest is
  still locked, upgrades are now withheld (no popup, no equip) and stored per
  save slot. The chapel then grants the Hunter Crest directly in its upgraded
  form. Eva's progression continues normally.
- The crest handover now hooks `ToolCrest.Unlock`, the point every crest
  acquisition goes through, instead of only the FSM `UnlockCrest` action, so
  item pickups, shops and NPC rewards follow the same rules.
- The chapel's popup and equip redirect no longer expires on a scene change.
  A chapel that grants the crest after its memory sequence is redirected
  correctly too.
- If the selection screen fails to open, the new save starts as Hunter instead
  of inheriting the choice of an older save in the same slot.

### Changed

- Rebuilt against the current game assemblies; `libs/` refreshed.
- Controller navigation follows the on-screen layout: elements are grouped into
  rows by position instead of a hard-coded 4 × 2 grid.
- Config: new per-slot key `SaveNStoredHunterUpgrade` (managed by the mod);
  `Seafarer` is a new valid value for `SaveN`.

## 2.3.0

Complete rewrite of the mod core. The old implementation faked the chosen
Crest's unlock state across the whole game (with a stack-trace check to spare
the inventory), which broke several game systems. The mod now keeps all crest
unlock states honest and tracks the chapel handover itself, per save slot.

### Fixed

- **The Slab:** the ambush is no longer fought bare-handed after Hornet visibly
  recovers her gear, and the starting Crest is no longer lost (stuck on a locked
  Hunter Crest with no way to change it) after save & quit during the capture
  sequence. The equipment-restore fallbacks of the game could not see any
  "visible" crest because of the faked unlock states.
- **Save repair:** saves already broken by the issue above are detected on load
  and the best unlocked crest (normally your starting Crest) is re-equipped
  automatically.
- **Starting-crest chapel locking itself:** the chapel of the chosen Crest
  (e.g. the Beast chapel and its Savage Beastfly fight, required for the second
  Beastfly wish and 100% completion) stayed open only until the Hunter Crest was
  obtained elsewhere; then it treated itself as completed and locked. Chapel
  completion is now tracked by the mod, independently of the Hunter Crest.
- **Chapel binding equip:** binding the chapel of your starting Crest now
  equips the newly granted Hunter Crest, like a vanilla binding would; the old
  behaviour left the previous Crest equipped and merely unequipped all tools.
- **Cursed Crest soft-lock:** starting Cursed, getting healed by the Belltown
  doctor and then getting cursed again in Act 3 left no way to be cured again
  (the doctor's treatment is a one-time event and the spines were spent). When
  the mod detects a cursed save whose cure was already used, it makes the
  doctor's treatment (including the required spines) available again.
- Act 3 curse now applies correctly for Cursed-start players (the crest grant
  event is no longer redirected to an equip of the Hunter Crest).
- Fixed wrong menu-state constants used when returning from the selection
  screen to the profile menu.

### Added

- **Controller and keyboard navigation** on the crest selection screen, using
  the game's own menu bindings (d-pad/stick + confirm/cancel, InControl-based,
  so custom bindings and all supported controllers work). Arrow keys, Enter and
  Escape work as a fallback. Mouse support is unchanged.
- **Localization:** crest names and descriptions on the selection screen and
  the "Bound the Crest of…" popup are resolved through the game's own
  localization sheets and follow the game language. The few mod-specific
  strings ship with translations (EN, FR, DE, ES, IT, PT, RU, JA, KO, ZH,
  ZH_TW).

### Changed

- Project restructured into `src/` (Core, Patches, UI, Features, Localization);
  the seven near-identical per-crest patch files were replaced by one
  data-driven implementation.
- All Harmony patches are installed once at startup and gated by the active
  save's session state; no more dynamic unpatch/repatch cycles.
- Config: the existing `SaveN` keys are unchanged (old configs keep working);
  a `SaveNChapelBound` key per slot was added to track the chapel handover.

### Migration notes

- Saves created with 2.2.0 or older have no chapel-completion data. If the
  chapel of your starting Crest was already bound, it will appear open again;
  binding it once more is harmless and marks it completed.
