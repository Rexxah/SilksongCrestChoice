# Silksong Crest Choice

[![Version](https://img.shields.io/badge/version-3.0.0-blue.svg)](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=files)
[![Downloads](https://img.shields.io/badge/downloads-11k+-green.svg)](https://www.nexusmods.com/hollowknightsilksong/mods/167)
[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.23.3-purple.svg)](https://github.com/BepInEx/BepInEx)

**Choose your starting Crest.** When you create a new save, a selection screen lets you begin your adventure with any Crest — Hunter (also evolved), Reaper, Wanderer, Beast, Witch, Shaman, Architect, Seafarer (Sea of Sorrow, also evolved) — or with one of two challenge starts, Cursed and Cloakless, instead of always starting as Hunter.

![Crest selection screen](new_ui.png)
_The selection screen shown after clicking "New Game"_

---

## Features

- **13 starting options on 9 cards**
  | Card | Variants |
  |---|---|
  | Hunter | Normal, Evolution 1, Evolution 2 |
  | Reaper, Wanderer, Beast, Witch, Shaman, Architect | — |
  | Seafarer (Sea of Sorrow) | Normal, Evolution 1 |
  | Challenge | Cursed, Cloakless |
- **Per-save choice** — each of the four save slots remembers its own Crest and variant
- **Full controller & keyboard support** — the selection screen uses the game's own menu bindings, or the mouse
- **Localized UI** — Crest names and descriptions come from the game's own localization sheets, so they follow the game language (FR, DE, ES, IT, PT, RU, JA, KO, ZH and more)
- **Progression stays intact** — the chapel of your starting Crest grants the **Hunter Crest** instead, so you still end up with the full set; every other chapel behaves normally
- **Steel Soul compatible**

## Selection screen controls

| Action | Controller | Keyboard | Mouse |
|---|---|---|---|
| Select a Crest | D-pad / left stick | Arrow keys (or your menu bindings) | Click the card |
| Previous / next variant | LB / RB | Q / E | Mouse wheel, the arrows, the pips, or click the variant name |
| Start with the Crest | Confirm | Confirm / Enter | Click the large panel on the right, or double-click the card |
| Back to the save slots | Cancel | Cancel / Escape | Click **Back** |

The large panel on the right always shows the selected Crest: its icon, name, description and, for cards with variants, the selected variant with page pips. Hovering a card only highlights it, so the panel keeps your selection while you move the mouse over to it. The screen opens on the Crest and variant last chosen for that save slot.

## How the Crest handover works

Starting with a non-Hunter Crest would normally leave a hole in the game's progression (your Crest's chapel would have nothing to give you). The mod closes that hole:

1. Your chosen Crest is unlocked and equipped from the first minute; the Hunter Crest starts locked (except for the Hunter starts, see the table below).
2. The chapel of your chosen Crest stays open, including its boss and memory sequence.
3. Binding that chapel grants and equips the **Hunter Crest** (with the regular "Bound the Crest of…" popup).
4. All other chapels, and every other way of obtaining Crests, work exactly like vanilla.

**Hunter Crest upgrades from Eva.** Eva can upgrade the Hunter Crest before you own it. In vanilla, an upgrade also unlocks the base crest, which would skip the chapel. The mod withholds the upgrade instead. It is stored for the save slot and granted together with the Hunter Crest when you bind the chapel, so the chapel then gives you the upgraded Hunter Crest directly. Eva's own progression continues normally.

### How each start gets the Hunter Crest

| Start | Hunter Crest |
|---|---|
| Hunter, Hunter Evolution 1 / 2 | Owned from the start, no handover. An evolution start unlocks every earlier version too, just like Eva's upgrade does. |
| Reaper, Wanderer, Beast, Witch, Shaman, Architect, Seafarer | Granted by the chapel (acquisition point) of the starting Crest. |
| Seafarer Evolution 1 | Starts with both Seafarer versions and the game's "Seafarer upgraded" state. Obtaining the Seafarer Crest in the game grants the Hunter Crest. |
| Cursed | No chapel: granted by the scripted curse scene in Shellwood. The scene is still available to a Hornet who started Cursed, before or after the doctor heals her. |
| Cloakless | Granted when Hornet gets a crest again — see below. |

Whenever the Hunter Crest is handed over, an upgrade Eva gave in the meantime is granted together with it.

### The Cloakless start

Hornet starts the way the game leaves her in The Slab: no crest, no cloak, no needle, fighting with her bare hands. Tools, the map and the journal are unavailable in this state, as in the game. The Hunter Crest comes back at the first of these moments:

- **She obtains her first crest** (usually by binding a chapel). She keeps and wears the new crest, and the Hunter Crest is added to her collection.
- **She reclaims her belongings at The Slab.** The game puts her gear back on; if she owns no other crest yet, she wears the Hunter Crest.

Memory sequences that temporarily equip a crest do not end the Cloakless phase.

The mod never fakes the unlock state of a Crest. Chapel completion is tracked separately per save slot, which avoids a whole class of progression bugs (see _Fixed issues_ below).

---

## Installation

1. Install [BepInEx 5.4.23.3](https://github.com/BepInEx/BepInEx/releases) for Hollow Knight: Silksong.
2. Download the latest release from [Nexus Mods](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=files) (or install via Vortex).
3. Extract into:
   ```
   Hollow Knight Silksong/BepInEx/plugins/SilksongCrestChoice/
   ```
   The folder must contain `SilksongCrestChoice.dll` and the `crest_bundle` file side by side.
4. Launch the game and start a **New Game** — the selection screen appears automatically.

## Configuration

The config file is created at `BepInEx/config/com.peacestudio.silksongcrestchoice.cfg`:

```ini
[SaveSlots]

## Starting crest for save slot 1.
Save1 = Hunter

## Managed by the mod. True once the chapel of the starting crest was bound on slot 1.
Save1ChapelBound = false

## Managed by the mod. Hunter Crest upgrade received from Eva before the Hunter Crest.
Save1StoredHunterUpgrade =

# ... same entries for Save2-Save4
```

- `SaveN` — the starting Crest of slot N. Valid values: `Hunter`, `Hunter_v2`, `Hunter_v3`, `Reaper`, `Wanderer`, `Warrior`, `Witch`, `Spell`, `Toolmaster`, `Seafarer`, `Seafarer_v2`, `Cursed`, `Cloakless`. Note the internal names: **Warrior = Beast**, **Spell = Shaman**, **Toolmaster = Architect**, **`_v2` / `_v3` = Evolution 1 / 2**.
- `SaveNChapelBound` — bookkeeping written by the mod; you normally never touch it. It turns `true` once the Hunter Crest was handed over (chapel bound, curse event, or the end of the Cloakless phase). Set it back to `false` if you want the chapel of your starting Crest to be bindable again.
- `SaveNStoredHunterUpgrade` — bookkeeping written by the mod (`Hunter_v2`, `Hunter_v3` or empty): the Eva upgrade waiting to be granted with the Hunter Crest.

You normally never need to edit this file — the selection screen writes it for you, and choosing a Crest for a new save resets all entries of that slot.

---

## What's new in 3.0.0

- New selection screen with a detail panel and animated tiles.
- Hunter Evolution 1 / 2 and Seafarer Evolution 1 starts.
- New **Cloakless** challenge start; Cursed moved to the shared **Challenge** card.
- **The Slab gives back the Crest you were captured with.** The game itself puts on the Hunter Crest as soon as you own it, whatever you wore before.
- The curse scene works for every start, and a Cursed start now receives the Hunter Crest there.

See [CHANGELOG.md](CHANGELOG.md) for the full list.

## Fixed issues (2.4.0)

- **Hunter Crest unlocked by Eva's upgrade** — upgrading the Hunter Crest at Eva unlocked the (still locked) base Hunter Crest as a side effect, bypassing the chapel of the starting Crest. Upgrades are now withheld and granted together with the Hunter Crest by the chapel. Every way of obtaining a Crest (chapel, item pickup, shop, NPC reward) now goes through the same handover logic.

## Fixed issues (2.3.0)

Version 2.3.0 is a full rewrite of the mod's core. The previous implementation faked the "unlocked" state of the chosen Crest globally, which confused several game systems. The new version keeps the real unlock state and instead tracks chapel completion itself. This fixes:

- **The Slab capture sequence** — equipment is correctly restored after the ambush; previously you had to fight bare-handed and could permanently lose your starting Crest (stuck on a locked Hunter Crest) after save & quit. Existing broken saves are **repaired automatically on load**.
- **Locked starting chapel** — the chapel of your starting Crest (e.g. the Beast chapel with its Savage Beastfly fight, required for the second Beastfly wish and 100%) no longer locks itself once you obtain the Hunter Crest elsewhere.
- **Binding your starting Crest's chapel** now properly equips the newly granted Hunter Crest, instead of leaving the old Crest equipped with all tools unequipped.
- **Cursed Crest soft-lock** — a player who started Cursed, was healed by the Belltown doctor and got cursed again in Act 3 could never be cured again (the doctor's one-time treatment and its spines were spent). The mod now detects this state and makes the treatment available again.
- The crest popup after binding shows the correct, localized Hunter Crest name and description in every language.

## Known limitations

- Selecting a Crest changes only the starting Crest; it does not rebalance early-game encounters. The Cursed and Cloakless starts are intentionally brutal.
- The Cloakless start uses the game's own Cloakless state, which may also restrict some movement abilities, as in The Slab.
- Evolved starts own the upgrades Eva would give; her dialogue may still offer them.
- Saves created with mod version ≤ 2.2.0 don't have chapel-completion data. If you had already bound your starting Crest's chapel, it may appear open again — binding it a second time is harmless (it grants nothing new and marks it completed).
- Saves where Eva already unlocked the Hunter Crest under an older mod version are left as they are; the mod never takes away a Crest you already own.
- If the running game version does not have a Crest (e.g. Seafarer without Sea of Sorrow), its card or variant is simply not shown.

---

## Building from source

Requirements: Visual Studio 2022 (or MSBuild) with .NET Framework 4.7.2 targeting pack.

```
msbuild SilksongCrestChoice.csproj /p:Configuration=Release
```

Game assemblies are not part of this repository. They are referenced from `libs/` (copy them from `Hollow Knight Silksong_Data/Managed` and `BepInEx/core` of your own installation, including `UnityEngine.AnimationModule.dll` for the menu Animators; `UnityEngine.AssetBundleModule.dll` lives in `Resources/`). Refresh them after every game update — compiling against the current assemblies is what catches API changes. The output DLL lands in `bin/Release/`.

### Project layout

```
SilksongCrestChoice/
├── src/
│   ├── CrestChoicePlugin.cs           # BepInEx entry point, patch installation
│   ├── Core/
│   │   ├── CrestRegistry.cs           # catalogue of the 13 starting options + Hunter upgrade line
│   │   ├── ModSession.cs              # runtime state of the active save
│   │   └── SlotConfig.cs              # per-slot persistence (crest, handover, stored upgrade)
│   ├── Patches/
│   │   ├── MenuPatches.cs             # intercepts "New Game" to show the selector
│   │   ├── NewGamePatches.cs          # applies the chosen crest to fresh saves
│   │   ├── CrestHandoverPatches.cs    # Hunter Crest handover, Eva upgrades, Cloakless phase
│   │   ├── SlabRecoveryPatches.cs     # gives back the crest worn when captured by The Slab
│   │   └── SaveRepairPatches.cs       # save sanitation (Slab, curse cure, missed curse handover)
│   ├── UI/
│   │   ├── CrestSelectionScreen.cs    # selection screen lifecycle, game UI/input hand-off
│   │   ├── CrestMenuView.cs           # binds the prefab: cards, variants, detail panel, localization
│   │   ├── CrestMenuModel.cs          # card / variant data read from the prefab
│   │   ├── CrestMenuEvents.cs         # pointer & selection events of the menu elements
│   │   ├── CrestHoverEffect.cs        # mouse-over highlight of cards and controls
│   │   └── CrestSelectionInput.cs     # controller & keyboard navigation
│   ├── Features/
│   │   └── BellBeastFeature.cs        # Bell Beast access for Architect/Cursed/Cloakless
│   └── Localization/
│       ├── GameLocalization.cs        # bridge to the game's Language system
│       └── ModText.cs                 # translations of mod-owned strings
├── UnityPrebUI/crest_bundle           # UI prefab AssetBundle
└── libs/                              # game + BepInEx reference assemblies (not in the repository, see above)
```

### Dependencies

- **BepInEx** 5.4.23.3+
- **HarmonyX** (bundled with BepInEx)
- **Hollow Knight: Silksong**

---

## License & distribution

**Proprietary — All Rights Reserved.**

- Source code is available for **viewing and educational purposes only**.
- Redistribution, re-uploading, mirroring, mod-pack inclusion and commercial use are **prohibited**.
- Official distribution happens **only** through [Nexus Mods](https://www.nexusmods.com/hollowknightsilksong/mods/167).
- Any use beyond personal gameplay requires the author's permission.

See [LICENSE.md](LICENSE.md) for the full terms.

**Copyright © 2025 Rexxah (PeaceStudio). All Rights Reserved.**

## Credits

Created by [Rexxah](https://www.nexusmods.com/hollowknightsilksong/users/54723662).

Thanks to Team Cherry for Hollow Knight: Silksong, the BepInEx team for the modding framework, and everyone who reported bugs — the Slab, Beast chapel and Cursed Crest reports directly shaped version 2.3.0.

## Support

- **Bug reports:** [Nexus Mods → Bugs](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=bugs)
- **Discussion:** [Nexus Mods → Posts](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=posts)
