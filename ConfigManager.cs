using BepInEx.Configuration;

namespace SilksongCrestChoice
{
    public class ConfigManager
    {
        private readonly ConfigFile configFile;

        public ConfigEntry<string> Save1 { get; private set; }
        public ConfigEntry<string> Save2 { get; private set; }
        public ConfigEntry<string> Save3 { get; private set; }
        public ConfigEntry<string> Save4 { get; private set; }

        public ConfigManager(ConfigFile file)
        {
            configFile = file;
        }

        public void Init()
        {
            Save1 = configFile.Bind("SaveSlots", "Save1", "Hunter", "Selected crest for Save 1 (Hunter, Reaper, Wanderer, Warrior, Witch, Toolmaster, Spell, Cursed)");
            Save2 = configFile.Bind("SaveSlots", "Save2", "Hunter", "Selected crest for Save 2 (Hunter, Reaper, Wanderer, Warrior, Witch, Toolmaster, Spell, Cursed)");
            Save3 = configFile.Bind("SaveSlots", "Save3", "Hunter", "Selected crest for Save 3 (Hunter, Reaper, Wanderer, Warrior, Witch, Toolmaster, Spell, Cursed)");
            Save4 = configFile.Bind("SaveSlots", "Save4", "Hunter", "Selected crest for Save 4 (Hunter, Reaper, Wanderer, Warrior, Witch, Toolmaster, Spell, Cursed)");
        }
    }
}
