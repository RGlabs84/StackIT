using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace StackIT
{
    [BepInPlugin(ModGUID, ModName, ModVersion)]
    public class Plugin : BaseUnityPlugin
    {
        internal const string ModName = "StackIT";
        internal const string ModVersion = "0.3.3";
        internal const string ModGUID = "wubarrk.stackit";

        internal static ManualLogSource Log;

        private readonly Harmony _harmony = new Harmony(ModGUID);

        private void Awake()
        {
            Log = Logger;

            // Initialize Configuration and ServerSync
            ConfigManager.Init(Config);

            // Apply Harmony patches
            _harmony.PatchAll();

            Logger.LogInfo($"{ModName} v{ModVersion} loaded successfully.");
        }
    }
}
