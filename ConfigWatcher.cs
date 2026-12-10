using System;
using System.IO;
using BepInEx.Configuration;

namespace StackIT
{
    /// <summary>
    /// Reads the cfg file again when it is edited on disk, on the side that owns the settings only.
    ///
    /// BepInEx does not watch its own files, so an admin who edits the server's StackIT cfg saw nothing until a
    /// restart. The server (or a host, or a client that has not joined) now reloads half a second after the last
    /// write, and ServerSync pushes the result to every player. A joined client never reloads, so the server's
    /// values stay in force. Same pattern as StabbyMcStabface's StabbySync.
    /// </summary>
    internal static class ConfigWatcher
    {
        private static ConfigFile _config;
        private static FileSystemWatcher _watcher;
        private static volatile bool _changed;
        private static DateTime _changedAt;

        internal static void Init(ConfigFile config)
        {
            _config = config;

            try
            {
                _watcher = new FileSystemWatcher(Path.GetDirectoryName(config.ConfigFilePath), Path.GetFileName(config.ConfigFilePath))
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
                    IncludeSubdirectories = false,
                    EnableRaisingEvents = true
                };

                _watcher.Changed += OnFile;
                _watcher.Created += OnFile;
                _watcher.Renamed += OnFile;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"The cfg file is not watched ({e.Message}): edits on disk are read at the next start.");
            }
        }

        private static void OnFile(object sender, FileSystemEventArgs e)
        {
            _changedAt = DateTime.UtcNow;
            _changed = true;
        }

        // True while this machine owns its settings. A joined client does not: ServerSync wrote the server's values into its cfg file.
        private static bool _wasSource = true;

        /// <summary>Main thread, from the plugin's Update.</summary>
        internal static void Tick()
        {
            bool source = ConfigManager.IsSourceOfTruth;
            if (source != _wasSource)
            {
                _wasSource = source;
                if (source && _config != null)
                {
                    // Just left a server. ServerSync has put this player's OWN values back in memory, but while connected it saved the
                    // SERVER's values into the cfg file, so the file on disk is stale. Reading it now would throw the player's own
                    // values away (found by the two-player test, 2026-12-10). Write memory over the file instead, and forget the
                    // file events seen while joined.
                    _changed = false;
                    try { _config.Save(); }
                    catch (Exception e) { Plugin.Log.LogWarning($"The cfg file could not be written back after leaving the server: {e.Message}"); }
                    _changedAt = DateTime.UtcNow;
                    return;
                }
            }

            if (!_changed || (DateTime.UtcNow - _changedAt).TotalSeconds < 0.5)
            {
                return;
            }

            _changed = false;

            if (_config == null || !File.Exists(_config.ConfigFilePath) || !ConfigManager.IsSourceOfTruth)
            {
                return;
            }

            try
            {
                _config.Reload();
                Plugin.Log.LogInfo("The cfg file changed on disk and was read again.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"The cfg file could not be read again: {e.Message}");
            }
        }
    }
}
