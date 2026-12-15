using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace SilksongCrestChoice
{
    /// <summary>
    /// Plugin entry point. Wires up configuration, installs all Harmony patches
    /// once at startup and hosts the coroutines started by the UI code.
    ///
    /// Patch behaviour is gated at runtime by <see cref="ModSession"/> instead of
    /// patching/unpatching dynamically, so the game always runs with a single,
    /// well-defined set of hooks.
    /// </summary>
    [BepInPlugin(Guid, PluginName, Version)]
    public sealed class CrestChoicePlugin : BaseUnityPlugin
    {
        public const string Guid = "com.peacestudio.silksongcrestchoice";
        public const string PluginName = "Silksong Crest Choice";
        public const string Version = "3.0.0";

        internal static CrestChoicePlugin Instance { get; private set; }
        internal static ManualLogSource Log { get; private set; }
        internal static SlotConfig SlotConfig { get; private set; }

        private Harmony harmony;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            SlotConfig = new SlotConfig(Config);

            harmony = new Harmony(Guid);
            MenuPatches.Install(harmony);
            NewGamePatches.Install(harmony);
            CrestHandoverPatches.Install(harmony);
            SlabRecoveryPatches.Install(harmony);
            SaveRepairPatches.Install(harmony);

            BellBeastFeature.Initialize();

            Log.LogInfo(PluginName + " " + Version + " loaded");
        }

        private void OnDestroy()
        {
            BellBeastFeature.Cleanup();
            if (harmony != null)
            {
                harmony.UnpatchSelf();
            }
        }
    }
}
