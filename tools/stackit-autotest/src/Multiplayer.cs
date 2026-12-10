// The two-party test's CLIENT side (Autotester Standard v2.2, section 5). The other party is the throwaway dedicated server, which runs
// StackIT alone: ServerSync decides everything this test looks at, so the server needs no driver of its own. The runner (run-mp.ps1)
// edits the server's cfg file and reads it back; the client and the runner talk through small files in STACKIT_MP_STATE.
//
// Scenarios (STACKIT_MP_SCENARIO), one client launch each:
//   admin     the client's Steam account is on the server's admin list. Joins; the server's values are in force over its own; a local-only
//             setting stays its own; the server's cfg edited on disk reaches it; its own edit reaches the server; leaving gives its own back.
//   nonadmin  the admin list is empty. Joins; its edit does NOT reach the server.
//   refused   a client that must not get in (StackIT 0.3.3, or no StackIT at all): the connection ends in an error, it never spawns.
// A scenario that does not run is reported by the runner as NOT ASSESSED, by name.
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace StackITAutoTest
{
    public partial class AutoTest
    {
        static string MpTarget => Environment.GetEnvironmentVariable("STACKIT_MP_TARGET");
        static string MpScenario => Environment.GetEnvironmentVariable("STACKIT_MP_SCENARIO") ?? "";
        static string MpState => Environment.GetEnvironmentVariable("STACKIT_MP_STATE") ?? "";

        static string MpFile(string name) => Path.Combine(MpState, name);
        static void MpTouch(string name) { try { File.WriteAllText(MpFile(name), "1"); } catch { } }

        IEnumerator MpMain()
        {
            Log($"multiplayer scenario '{MpScenario}' against {MpTarget}");
            if (MpScenario == "refused") { yield return RunPhase("J", "try to join and be refused", MpRefused); yield break; }

            yield return RunPhase("J", "join the dedicated server", MpJoin);
            if (!inWorld) yield break;
            if (MpScenario == "admin") yield return RunPhase("M", "an admin: the server's values in force, its cfg edit on disk, the admin's own edit, leaving", MpAdmin);
            else yield return RunPhase("N", "not an admin: the edit is refused", MpNonAdmin);
        }

        static string Pw => Environment.GetEnvironmentVariable("STACKIT_MP_PASSWORD") ?? "";

        static void MpConnect()
        {
            var profile = EnsureCharacter();
            Game.SetProfile(profile.GetFilename(), profile.m_fileSource);
            string target = MpTarget;
            int c = target.LastIndexOf(':');
            typeof(FejdStartup).GetProperty("ServerPassword", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                .GetSetMethod(true).Invoke(null, new object[] { Pw });
            ZNet.m_onlineBackend = OnlineBackendType.Steamworks;
            ZNet.SetServer(false, false, false, "", Pw, null);
            ZNet.SetServerHost(target.Substring(0, c), int.Parse(target.Substring(c + 1), IC), OnlineBackendType.Steamworks);
            FejdStartup.instance.LoadMainScene();
        }

        IEnumerator MpJoin()
        {
            inWorld = false;
            MpConnect();
            float t0 = Time.realtimeSinceStartup;
            yield return WaitFor(() => Player.m_localPlayer != null && ZoneSystem.instance != null && ZoneSystem.instance.IsActiveAreaLoaded() && !Player.m_localPlayer.IsTeleporting(), 600f);
            if (!waitOk) { Result("FAIL", "join", $"not in the server's world within 600 s (status {ZNet.GetConnectionStatus()})"); yield break; }
            Result("PASS", "join", $"in {MpTarget}'s world after {Time.realtimeSinceStartup - t0:0} s, scenario {MpScenario}");
            yield return Sec(4f);
            Player.m_localPlayer.SetGodMode(true);
            inWorld = true;
        }

        IEnumerator MpRefused()
        {
            MpConnect();
            float t0 = Time.realtimeSinceStartup;
            // refused = the connection reports an error and no player ever spawns
            yield return WaitFor(() => Player.m_localPlayer != null || IsError(ZNet.GetConnectionStatus()), 150f);
            if (Player.m_localPlayer != null) { Result("FAIL", "refused", "the client got into the world: it should have been turned away"); yield break; }
            var status = ZNet.GetConnectionStatus();
            yield return Sec(2f);
            Check(IsError(status) && (status == ZNet.ConnectionStatus.ErrorVersion || status == ZNet.ConnectionStatus.ErrorDisconnected),
                "the server turned this client away", $"connection status {status} after {Time.realtimeSinceStartup - t0:0} s, never spawned (the runner also looks for the server's own refusal line)");
        }

        static bool IsError(ZNet.ConnectionStatus s) => s == ZNet.ConnectionStatus.ErrorVersion || s == ZNet.ConnectionStatus.ErrorDisconnected
            || s == ZNet.ConnectionStatus.ErrorConnectFailed || s == ZNet.ConnectionStatus.ErrorPassword || s == ZNet.ConnectionStatus.ErrorFull;

        static int ResinCap() => ObjectDB.instance == null || ObjectDB.instance.GetItemPrefab("Resin") == null ? -1 : Cap("Resin");

        // ------------------------------------------------------------------------------------------ the admin
        IEnumerator MpAdmin()
        {
            // The client's own cfg (written by the runner) says Stack Multiplier 10 and Harvest All Modifier LeftControl; the server's says 3 and its own overrides.
            yield return WaitFor(() => StackIT.ConfigManager.StackSizeOverrides.Value == "Resin:1000", 40f);
            Check(waitOk, "M1 the server's Stack Size Overrides (Resin:1000) arrive on connect, over the client's own (empty)", $"in force: '{StackIT.ConfigManager.StackSizeOverrides.Value}'");
            Check(Near(StackIT.ConfigManager.StackMultiplier.Value, 3f, 0.001f), "M1 the server's Stack Multiplier (3) is in force over the client's own cfg (10)", $"in force: {StackIT.ConfigManager.StackMultiplier.Value}");
            yield return WaitFor(() => ResinCap() == 1000, 15f);
            Check(waitOk, "M2 the synced value is APPLIED: Resin's cap is 1000 in the joined world", $"cap {ResinCap()}");
            Check(StackIT.ConfigManager.HarvestAllModifier.Value == KeyCode.LeftControl, "M3 a local-only setting stays the player's own (Harvest All Modifier = LeftControl)", $"{StackIT.ConfigManager.HarvestAllModifier.Value}");

            // the server's cfg edited on disk: the runner changes Resin:1000 to Resin:2000 and tells us
            MpTouch("ready-edit-1.txt");
            yield return WaitFor(() => File.Exists(MpFile("edited-1.txt")), 90f);
            if (!waitOk) { Result("SKIP", "M4 server cfg edit", "the runner never edited the server's cfg"); }
            else
            {
                yield return WaitFor(() => StackIT.ConfigManager.StackSizeOverrides.Value == "Resin:2000" && ResinCap() == 2000, 30f);
                Check(waitOk, "M4 the server's cfg file edited on disk reaches the joined client, in force and applied, with no restart", $"in force '{StackIT.ConfigManager.StackSizeOverrides.Value}', Resin cap {ResinCap()}");
            }

            // the admin's own change goes to the server
            StackIT.ConfigManager.StackSizeOverrides.Value = "Resin:300";
            MpTouch("ready-edit-2.txt");
            yield return WaitFor(() => File.Exists(MpFile("saw-300.txt")), 60f);
            string saw = File.Exists(MpFile("saw-300.txt")) ? File.ReadAllText(MpFile("saw-300.txt")).Trim() : "(no answer)";
            Check(saw == "yes", "M5 an admin's edit reaches the server (its cfg file now says Resin:300)", $"server's cfg: {saw}");

            // leaving: the client's own values come back
            Log("leaving the server");
            try { Game.instance.Logout(true, true); } catch (Exception e) { Log("logout threw: " + e.Message); }
            yield return WaitFor(() => ZNet.instance == null && Player.m_localPlayer == null, 60f);
            yield return WaitFor(() => StackIT.ConfigManager.StackSizeOverrides.Value == "" && Near(StackIT.ConfigManager.StackMultiplier.Value, 10f, 0.001f), 30f);
            Check(waitOk, "M6 after leaving, the client's own values are back (empty overrides, Stack Multiplier 10)", $"overrides '{StackIT.ConfigManager.StackSizeOverrides.Value}', multiplier {StackIT.ConfigManager.StackMultiplier.Value}");
            yield return Sec(1.0f);
            int expected = ObjectDB.instance != null && ObjectDB.instance.GetItemPrefab("Resin") != null ? 500 : -1;
            if (expected < 0) Result("SKIP", "M6b the client's own cap is applied again", "no ObjectDB in the menu to read");
            else Check(ResinCap() == expected, "M6b the client's own stack size is applied again (Resin 50 x 10 = 500)", $"cap {ResinCap()}");
        }

        // ------------------------------------------------------------------------------------------ a player who is not an admin
        IEnumerator MpNonAdmin()
        {
            yield return WaitFor(() => StackIT.ConfigManager.StackSizeOverrides.Value == "Resin:1000", 40f);
            Check(waitOk, "N1 a non-admin gets the server's values too (Resin:1000)", $"in force: '{StackIT.ConfigManager.StackSizeOverrides.Value}'");

            StackIT.ConfigManager.StackSizeOverrides.Value = "Resin:555";
            MpTouch("ready-edit-3.txt");
            yield return WaitFor(() => File.Exists(MpFile("saw-555.txt")), 60f);
            string saw = File.Exists(MpFile("saw-555.txt")) ? File.ReadAllText(MpFile("saw-555.txt")).Trim() : "(no answer)";
            Check(saw == "no", "N2 a non-admin's edit is refused: the server's cfg file never took Resin:555", $"server's cfg took it: {saw}");
            yield return Sec(2f);
            Result("INFO", "N3 what the refused client sees afterwards", $"its own value '{StackIT.ConfigManager.StackSizeOverrides.Value}', Resin cap {ResinCap()}");
        }
    }
}
