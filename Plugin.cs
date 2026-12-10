using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace StackIT
{
    [BepInPlugin(ModGUID, ModName, ModVersion)]
    public class Plugin : BaseUnityPlugin
    {
        internal const string ModName = "StackIT";
        internal const string ModVersion = "0.4.0";
        internal const string ModGUID = "wubarrk.stackit";

        internal static ManualLogSource Log;

        private readonly Harmony _harmony = new Harmony(ModGUID);

        private void Awake()
        {
            Log = Logger;

            // Initialize Configuration and ServerSync
            ConfigManager.Init(Config);
            ConfigWatcher.Init(Config);

            // 9L: StackIT's words in every language (StackITLocalization.cs). The files are read once here; a Localization
            // that is already up gets the words now, every later language from the SetupLanguage postfix.
            StackITLocalization.Setup();
            StackITLocalization.ApplyToExisting();

            // Apply Harmony patches
            _harmony.PatchAll();

            Logger.LogInfo($"{ModName} v{ModVersion} loaded successfully.");
        }

        private void Update()
        {
            // Settings that changed a moment ago are applied once, and a cfg edited on disk is read again.
            ConfigWatcher.Tick();
            ConfigManager.Tick();
        }
    }
}
