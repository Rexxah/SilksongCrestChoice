# 🎯 Silksong Crest Choice

[![Version](https://img.shields.io/badge/version-2.2.0-blue.svg)](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=files)
[![Downloads](https://img.shields.io/badge/downloads-11k+-green.svg)](https://www.nexusmods.com/hollowknightsilksong/mods/167)
[![Endorsements](https://img.shields.io/badge/endorsements-157-orange.svg)](https://www.nexusmods.com/hollowknightsilksong/mods/167)
[![BepInEx](https://img.shields.io/badge/BepInEx-5.4.23.3-purple.svg)](https://github.com/BepInEx/BepInEx)

**Choose your starting Crest!** This mod lets you pick which Crest you want to begin your adventure with - no need to wait until you find a Chapel. Start with Hunter, Reaper, Wanderer, Beast, Witch, Shaman, Architect, or even Cursed! Perfect for trying different playstyles or challenging yourself from the start.

![Crest Selection Screen](screenshots/crest_selection.png)
_The Crest selection screen showing all 8 available Crests_

---

## 📖 What does this mod do?

**Crest Choice** allows you to select which Crest you want to start your new game with, instead of being forced to use the default Hunter Crest.

In the base game, you're always stuck with Hunter Crest at the beginning, and you can only switch to other Crests after finding specific Chapels:

- 🏹 **Hunter** - Default starting Crest
- ⚰️ **Reaper** - Unlocked at Chapel of the Reaper
- 🌍 **Wanderer** - Unlocked at Chapel of the Wanderer
- 🐺 **Beast** - Unlocked at Chapel of the Beast
- 🔮 **Witch** - Unlocked after healing Cursed crest
- 🌟 **Shaman** - Unlocked at Chapel of the Shaman
- 🏛️ **Architect** - Unlocked at Chapel of the Architect
- 💀 **Cursed** - Special Crest with unique effects

**With this mod, you can pick any of these Crests right from the start when creating a new save file!**

---

## 🎮 How does it work?

When you click **"New Game"** from the main menu, instead of jumping straight into the game, a custom Crest selection screen appears showing you all 8 available Crests as beautiful cards.

![Main Menu](screenshots/main_menu.png)
_Click "New Game" to see the Crest selection screen_

Simply:

1. Click on the Crest card you want to use
2. Confirm your choice
3. Start your adventure with your chosen Crest!

![Crest Cards](screenshots/crest_cards.png)
_Each Crest is displayed as a beautiful card with its icon_

The mod remembers your choice separately for each save slot (Save 1, Save 2, Save 3, Save 4), so you can have different Crests on different saves.

---

## ✨ Features

- ✅ **8 Crests to choose from** - All vanilla Crests plus Cursed
- ✅ **Custom UI** - Beautiful card-based selection screen
- ✅ **Per-save configuration** - Each save slot remembers its own choice
- ✅ **Works with all Acts** - Start with Act 1, Act 2, or Act 3
- ✅ **Full compatibility** - Properly handles unlocks, UI, saves, and Steel Soul mode

![All Crests](screenshots/all_crests.png)
_All 8 Crests available: Hunter, Reaper, Wanderer, Beast, Witch, Shaman, Architect, and Cursed_

---

## 🎨 Perfect for:

- 💪 **Challenge runs** - Try starting with Cursed Crest for extra difficulty
- ⏱️ **Speedrunning** - Skip the Chapel detours and go straight to your preferred playstyle
- 🔄 **Build variety** - Test different Crest combinations without replaying the early game
- 🎯 **New game+ feel** - Start your next playthrough with a fresh experience

---

## 📝 How the Crest system works

When you start with a non-Hunter Crest:

- Your chosen Crest is equipped at game start
- Hunter Crest is locked (not available in inventory)
- When you find the Chapel for your starting Crest - it **unlocks Hunter Crest instead**
- All other Chapels work normally - unlock their respective Crests

This means you'll eventually have access to all Crests, just like in the base game, but you get to start with the one you want!

---

## 📦 Installation

### Automatic (Recommended)

1. Install **[BepInEx 5.4.23.3](https://github.com/BepInEx/BepInEx/releases)** for Hollow Knight: Silksong
2. Download **[Vortex Mod Manager](https://www.nexusmods.com/about/vortex/)**
3. Install **Silksong Crest Choice** directly through Vortex from **[Nexus Mods](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=files)**

### Manual

1. Install **[BepInEx 5.4.23.3](https://github.com/BepInEx/BepInEx/releases)** for Hollow Knight: Silksong
2. Download the latest version (v2.2.0) from **[Nexus Mods](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=files)**
3. Extract the contents to:
   ```
   Hollow Knight Silksong/BepInEx/plugins/SilksongCrestChoice/
   ```
4. Launch the game
5. When creating a new game, you'll see the Crest selection screen! 🎉

---

## 🗂️ Configuration

The mod automatically creates a configuration file at:

```
BepInEx/config/com.peacestudio.silksongcrestchoice.cfg
```

You can manually edit this file to change the default Crest for each save slot:

```ini
[SaveSlots]
## Selected crest for Save 1
Save1 = Hunter

## Selected crest for Save 2
Save2 = Hunter

## Selected crest for Save 3
Save3 = Hunter

## Selected crest for Save 4
Save4 = Hunter
```

Valid values: `Hunter`, `Reaper`, `Wanderer`, `Warrior`, `Witch`, `Toolmaster`, `Spell`, `Cursed`

---

## 💡 Tips

- 🆕 **First playthrough?** Stick with Hunter to experience the game as intended
- 💀 **Want a challenge?** Try Cursed Crest with Steel Soul mode
- 🏃 **Speedrunning?** Pick the Crest that matches your route strategy
- 🧪 **Experimenting?** Each save slot can use a different Crest!
- ⚠️ **Insane difficulty**: If you complete the game with Cursed Crest from the start, share your achievement!

---

## 🛠️ Technical Details

### Project Structure

```
SilksongCrestChoice/
├── MainRun.cs              # Main plugin and Harmony patches
├── ConfigManager.cs        # Configuration management
├── CrestChoiceUI.cs        # Custom UI implementation
├── BellBeast_CrestFeature.cs
├── Cursed_Crest.cs
├── Reaper_Crest.cs
├── Spell_Crest.cs
├── Toolmaster_Crest.cs
├── Wanderer_Crest.cs
├── Warrior_Crest.cs
├── Witch_Crest.cs
├── UnityPrebUI/
│   └── crest_bundle        # UI asset bundle
└── libs/                   # Required libraries
```

### Dependencies

- **BepInEx** 5.4.23.3 or higher
- **Harmony** (included with BepInEx)
- **Hollow Knight: Silksong**

---

## 🐛 Known Issues

If you encounter any issues, please report them on the [Bugs tab](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=bugs) on Nexus Mods.

---

## 🤝 Contributing

Contributions are welcome! Feel free to:

- Report bugs
- Suggest new features
- Submit pull requests

---

## 📜 License & Distribution

**⚠️ Proprietary License - All Rights Reserved**

- ✅ Source code is available for **viewing and educational purposes only**
- ❌ **Redistribution, re-uploading, or mirroring is PROHIBITED**
- ❌ **Commercial use is PROHIBITED**
- ❌ **Publishing on other platforms is PROHIBITED**
- 🔒 **Official distribution ONLY through [Nexus Mods](https://www.nexusmods.com/hollowknightsilksong/mods/167)**
- 📧 **Author permission required** for any use beyond personal gameplay

See [LICENSE.md](LICENSE.md) for full terms.

### Important Notice

This mod may **ONLY** be distributed through its official Nexus Mods page. Any other distribution, including:

- Re-uploading to other mod sites
- Including in mod packs without permission
- Mirroring on file hosting services
- Commercial distribution

**...is strictly prohibited and violates the license terms.**

**Copyright © 2025 Rexxah (PeaceStudio). All Rights Reserved.**

---

## �‍💻 Author

Created by **[Rexxah](https://www.nexusmods.com/hollowknightsilksong/users/54723662)**

## 🙏 Acknowledgments

- Team Cherry for creating Hollow Knight: Silksong
- BepInEx team for the modding framework
- The Hollow Knight modding community
- All users who provided feedback and suggestions

---

## 📞 Support

- **Nexus Mods**: [Silksong Crest Choice](https://www.nexusmods.com/hollowknightsilksong/mods/167)
- **Download**: [Get the latest version](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=files)
- **Bug Reports**: [Report on Nexus Mods](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=bugs)
- **Discussion**: [Join the conversation](https://www.nexusmods.com/hollowknightsilksong/mods/167?tab=posts)

---

## 📸 Screenshots

To add screenshots to this README, create a `screenshots` folder in your repository and add the following images:

- `crest_selection.png` - The main Crest selection screen
- `main_menu.png` - The main menu with "New Game" option
- `crest_cards.png` - Close-up of the Crest cards
- `all_crests.png` - Overview of all 8 available Crests
- `gameplay.png` - (Optional) In-game screenshot showing the selected Crest in action

---

<div align="center">

**Enjoy your customized Silksong experience! 🎮**

Made with ❤️ by the Hollow Knight modding community

</div>
