// Phases S (the stack and weight rules), H (Harvest All) and R (typing a setting): the claims of DESIGN.md that a single
// player can show. Each check states what it claims and the numbers it saw.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using StackIT;
using UnityEngine;

namespace StackITAutoTest
{
    public partial class AutoTest
    {
        // ------------------------------------------------------------------------------------------ helpers
        static GameObject Pre(string n) => ObjectDB.instance.GetItemPrefab(n);
        static ItemDrop.ItemData.SharedData Sh(string n) => Pre(n).GetComponent<ItemDrop>().m_itemData.m_shared;
        static int Cap(string n) => Sh(n).m_maxStackSize;
        static float Wt(string n) => Sh(n).m_weight;

        static Dictionary<ItemCategory, ConfigEntry<float>> CatEntries(string field) =>
            (Dictionary<ItemCategory, ConfigEntry<float>>)AccessTools.Field(typeof(ConfigManager), field).GetValue(null);
        static Dictionary<ResourceGroup, ConfigEntry<float>> ResEntries() =>
            (Dictionary<ResourceGroup, ConfigEntry<float>>)AccessTools.Field(typeof(ConfigManager), "StackByResource").GetValue(null);

        /// <summary>Every category and resource entry back to 0 ("follow the next level"), for stack and weight.</summary>
        static void ZeroGroups()
        {
            foreach (var e in CatEntries("StackByCategory").Values) e.Value = 0f;
            foreach (var e in CatEntries("WeightByCategory").Values) e.Value = 0f;
            foreach (var e in ResEntries().Values) e.Value = 0f;
        }

        static readonly Dictionary<string, int> V = new Dictionary<string, int>();
        static readonly Dictionary<string, float> W = new Dictionary<string, float>();
        static readonly string[] Names = { "Wood", "FineWood", "Stone", "Flint", "Raspberry", "CryptKey", "SwordBronze", "Resin", "CopperOre" };

        /// <summary>Multiplier 1 for stacks and weight, singles left at one, nothing set: what the prefabs hold is vanilla.</summary>
        static IEnumerator Baseline()
        {
            yield return Reset();
            ZeroGroups();
            ConfigManager.StackMultiplier.Value = 1f;
            ConfigManager.SingleItemsStackSize.Value = 1;
            ConfigManager.WeightMultiplier.Value = 1f;
            ConfigManager.MinimumItemWeight.Value = 0f;
            yield return Sec(1.2f);
            V.Clear(); W.Clear();
            foreach (string n in Names)
            {
                if (Pre(n) == null) continue;
                V[n] = Cap(n); W[n] = Wt(n);
            }
        }

        static IEnumerator Put<T>(ConfigEntry<T> entry, T value) { entry.Value = value; yield return Sec(1.0f); }

        // ------------------------------------------------------------------------------------------ S: the rules
        IEnumerator PhaseS()
        {
            yield return Baseline();
            var missing = Names.Where(n => !V.ContainsKey(n)).ToList();
            Check(missing.Count == 0, "S0 the test items exist in this game version", missing.Count == 0 ? string.Join(", ", Names.Select(n => $"{n} {V[n]}/{W[n]:0.##}")) : "missing: " + string.Join(", ", missing));
            if (missing.Count > 0) yield break;
            Check(V["Wood"] > 1 && V["Flint"] > 1 && V["Raspberry"] > 1 && V["CryptKey"] == 1 && V["SwordBronze"] == 1, "S0 vanilla caps look right (Wood, Flint, Raspberry stack; the key and the sword do not)", $"Wood {V["Wood"]}, Flint {V["Flint"]}, Raspberry {V["Raspberry"]}, CryptKey {V["CryptKey"]}, SwordBronze {V["SwordBronze"]}");

            // D1.2 the ceiling is applied last
            yield return Put(ConfigManager.StackMultiplier, 3f);
            yield return Put(ConfigManager.MaxStackSize, 100);
            Check(Cap("Wood") == Math.Min(V["Wood"] * 3, 100), "S1 Max Stack Size clamps what the multiplier gives", $"Wood {V["Wood"]} x 3 = {V["Wood"] * 3}, ceiling 100 -> {Cap("Wood")}");
            yield return Put(ConfigManager.MaxStackSize, 9999);

            // D1.3 single items: a flat size, never multiplied
            yield return Put(ConfigManager.SingleItemsStackSize, 50);
            Check(Cap("CryptKey") == 50, "S2 Single Items Stack Size gives a key 50, not 50 x the multiplier of 3", $"CryptKey vanilla {V["CryptKey"]} -> {Cap("CryptKey")}");
            yield return Put(ConfigManager.SingleItemsStackSize, 1);
            Check(Cap("CryptKey") == 1, "S2 Single Items Stack Size 1 leaves keys at one", $"CryptKey {Cap("CryptKey")}");
            yield return Put(ConfigManager.StackMultiplier, 1f);

            // D1.4 category, D1.5 resource
            CatEntries("StackByCategory")[ItemCategory.Materials].Value = 2f;
            yield return Sec(1.0f);
            Check(Cap("Flint") == V["Flint"] * 2 && Cap("Raspberry") == V["Raspberry"], "S3 a category multiplier moves its items only (Materials x2: Flint yes, Raspberry no)", $"Flint {V["Flint"]} -> {Cap("Flint")}, Raspberry {V["Raspberry"]} -> {Cap("Raspberry")}");
            CatEntries("StackByCategory")[ItemCategory.Materials].Value = 0f;
            ResEntries()[ResourceGroup.Wood].Value = 4f;
            yield return Sec(1.0f);
            Check(Cap("Wood") == V["Wood"] * 4 && Cap("FineWood") == V["FineWood"] * 4 && Cap("Stone") == V["Stone"], "S4 a resource multiplier moves its group only (Wood x4: Wood and FineWood yes, Stone no)", $"Wood {V["Wood"]} -> {Cap("Wood")}, FineWood {V["FineWood"]} -> {Cap("FineWood")}, Stone {V["Stone"]} -> {Cap("Stone")}");

            // D1.6 the whole order, most specific last: each step is undone to show the next level down
            ConfigManager.StackMultiplier.Value = 2f;
            CatEntries("StackByCategory")[ItemCategory.Materials].Value = 3f;
            ResEntries()[ResourceGroup.Wood].Value = 4f;
            ConfigManager.StackMultiplierOverrides.Value = "Wood:5";
            yield return Sec(1.0f);
            int w = V["Wood"];
            var ladder = new List<string>();
            bool ok = true;
            Action<string, int> step = (what, want) => { int got = Cap("Wood"); ladder.Add($"{what} {got}"); if (got != want) { ok = false; ladder.Add($"(want {want})"); } };
            step("per-item x5", w * 5);
            yield return Put(ConfigManager.StackMultiplierOverrides, ""); step("resource x4", w * 4);
            ResEntries()[ResourceGroup.Wood].Value = 0f; yield return Sec(1.0f); step("category x3", w * 3);
            CatEntries("StackByCategory")[ItemCategory.Materials].Value = 0f; yield return Sec(1.0f); step("global x2", w * 2);
            yield return Put(ConfigManager.SingleItemsStackSize, 7);   // not for Wood: it already stacks
            step("single-size setting ignored for an item that stacks", w * 2);
            yield return Put(ConfigManager.StackSizeOverrides, "Wood:77"); step("size override", 77);
            yield return Put(ConfigManager.StackExcludedItems, "Wood"); step("excluded", w);
            Check(ok, "S5 the order holds: per-item x5, resource, category, global, then a size override beats them all, and Excluded beats that", string.Join(", ", ladder));

            // D1.11 gear never stacks, an override aimed at it is ignored
            yield return Put(ConfigManager.StackExcludedItems, "");
            yield return Put(ConfigManager.StackSizeOverrides, "SwordBronze:500");
            yield return Put(ConfigManager.StackMultiplier, 3f);
            Check(Cap("SwordBronze") == 1, "S6 a sword never stacks, even with an override of 500 and a multiplier of 3", $"SwordBronze cap {Cap("SwordBronze")}");

            // D1.12 name forms, case, bad entries
            yield return Put(ConfigManager.StackSizeOverrides, "wOOd:77, $item_flint:88, Resin:abc, Stone:NaN, :5, CopperOre:");
            Check(Cap("Wood") == 77 && Cap("Flint") == 88, "S7 an override takes any case and the shared name token ($item_flint)", $"wOOd:77 -> Wood {Cap("Wood")}, $item_flint:88 -> Flint {Cap("Flint")}");
            Check(Cap("Resin") == V["Resin"] * 3 && Cap("Stone") == V["Stone"] * 3 && Cap("CopperOre") == V["CopperOre"] * 3, "S7 bad entries (abc, NaN, no name, no number) are ignored: those items keep the multiplier", $"Resin {Cap("Resin")}, Stone {Cap("Stone")}, CopperOre {Cap("CopperOre")} (x3 of {V["Resin"]}, {V["Stone"]}, {V["CopperOre"]})");
            yield return Put(ConfigManager.StackSizeOverrides, "");
            yield return Put(ConfigManager.StackMultiplierOverrides, "Flint:0, Resin:-2, Stone:2");
            Check(Cap("Flint") == V["Flint"] * 3 && Cap("Resin") == V["Resin"] * 3 && Cap("Stone") == V["Stone"] * 2, "S7 a multiplier override of zero or less is ignored; a good one still counts", $"Flint:0 -> {Cap("Flint")}, Resin:-2 -> {Cap("Resin")}, Stone:2 -> {Cap("Stone")}");
            yield return Put(ConfigManager.StackMultiplierOverrides, "");

            // D1.13 the resource groups' names exist in this game version
            var names = new List<string>();
            foreach (ResourceGroup g in ResourceGroups.All) names.AddRange(ResourceGroups.MembersOf(g).Split(',').Select(s => s.Trim()));
            var gone = names.Where(n => Pre(n) == null).ToList();
            Check(gone.Count == 0, $"S8 every prefab name in the Wood, Stone, Metal and Leather groups exists in this game ({names.Count} names)", gone.Count == 0 ? "all found" : "missing: " + string.Join(", ", gone));

            // ---- weight
            yield return Baseline();
            ConfigManager.WeightMultiplier.Value = 0.5f;
            CatEntries("WeightByCategory")[ItemCategory.Materials].Value = 2f;
            yield return Sec(1.0f);
            Check(Near(Wt("Flint"), W["Flint"] * 2f, 0.001f) && Near(Wt("Raspberry"), W["Raspberry"] * 0.5f, 0.001f), "S9 a weight category multiplier replaces the global one for its items only (Materials x2, global 0.5)", $"Flint {W["Flint"]:0.###} -> {Wt("Flint"):0.###}, Raspberry {W["Raspberry"]:0.###} -> {Wt("Raspberry"):0.###}");
            CatEntries("WeightByCategory")[ItemCategory.Materials].Value = 0f;

            ConfigManager.WeightMultiplier.Value = 0.001f;
            ConfigManager.MinimumItemWeight.Value = 0.05f;
            yield return Sec(1.0f);
            Check(Near(Wt("Flint"), 0.05f, 0.0001f), "S10 Minimum Item Weight is a floor: a weight that would round to nothing is held at 0.05", $"Flint {W["Flint"]:0.###} x 0.001 -> {Wt("Flint"):0.####}");
            // "Weightless stays weightless" (D2.4). No vanilla item weighs 0 in 1.0.32, but a MODDED one can: make one. A copy of Raspberry whose
            // weight is 0, added to the ObjectDB the way a mod adds an item; ZNetView.m_forceDisableInit keeps it from becoming a world object.
            GameObject ghost = null;
            try
            {
                ZNetView.m_forceDisableInit = true;
                ghost = UnityEngine.Object.Instantiate(Pre("Raspberry"));
                ZNetView.m_forceDisableInit = false;
                ghost.name = "StackITTestWeightless";
                var gd = ghost.GetComponent<ItemDrop>();
                gd.m_itemData.m_shared.m_weight = 0f;
                // a real modded PREFAB is not a copy of anything: without this it would be a live Raspberry (its m_dropPrefab), and the live update
                // would rightly pull it to Raspberry's weight
                gd.m_itemData.m_dropPrefab = ghost;
                ObjectDB.instance.m_items.Add(ghost);
            }
            catch (Exception e) { ZNetView.m_forceDisableInit = false; Result("SKIP", "S10 weightless stays weightless", "could not make a modded zero-weight item: " + e.Message); }
            if (ghost != null)
            {
                yield return Put(ConfigManager.MinimumItemWeight, 0.06f);   // a change makes StackIT sweep, and meet the new item for the first time
                float gw = ghost.GetComponent<ItemDrop>().m_itemData.m_shared.m_weight;
                Check(gw == 0f && Near(Wt("Flint"), 0.06f, 0.0001f), "S10 weightless stays weightless: a (modded) item that weighs 0 still weighs 0 under a 0.06 floor, while Flint is held at it", $"the zero-weight item {gw}, Flint {Wt("Flint"):0.####}");
                ObjectDB.instance.m_items.Remove(ghost);
                UnityEngine.Object.Destroy(ghost);
            }
            ConfigManager.MinimumItemWeight.Value = 0f;

            // D2.3 the bonus reaches every item, D2.5 excluded is exempt
            ConfigManager.WeightMultiplier.Value = 1f;
            ConfigManager.WeightReductionBonus.Value = 50f;
            yield return Sec(1.0f);
            var bad = Names.Where(n => W[n] > 0f && !Near(Wt(n), W[n] * 0.5f, 0.001f)).ToList();
            Check(bad.Count == 0, "S11 Weight Reduction Bonus 50 halves every item's weight (9 items, gear included)", bad.Count == 0 ? string.Join(", ", Names.Select(n => $"{n} {W[n]:0.##}->{Wt(n):0.##}")) : "wrong: " + string.Join(", ", bad.Select(n => $"{n} {W[n]}->{Wt(n)}")));
            yield return Put(ConfigManager.WeightExcludedItems, "Flint");
            Check(Near(Wt("Flint"), W["Flint"], 0.0001f) && Near(Wt("Wood"), W["Wood"] * 0.5f, 0.001f), "S12 an Excluded weight item keeps its vanilla weight, the rest still follow the bonus", $"Flint {W["Flint"]:0.###} -> {Wt("Flint"):0.###}, Wood {W["Wood"]:0.###} -> {Wt("Wood"):0.###}");
            yield return Put(ConfigManager.WeightExcludedItems, "");
            ConfigManager.WeightReductionBonus.Value = 0f;
            yield return Reset();
        }

        // ------------------------------------------------------------------------------------------ V: the store page's pictures
        static void GiveItem(Inventory inv, string name, int amount) { if (Pre(name) != null) inv.AddItem(name, amount, 1, 0, 0L, "", new Vector2i(-1, -1), false); }

        /// <summary>
        /// The two pictures of the store page, taken at 1920x1080 on the DLL under test (README schema v4): the hero (an inventory of
        /// full stacks at the out-of-the-box 3x) and the NEW IN picture (a Resin stack that grew past its old cap of 150 to 600 the moment
        /// Stack Size Overrides = Resin:1000 was set, with the inventory open all the time).
        /// </summary>
        static void Declutter()
        {
            // the store page's subject is the inventory grid: the crafting list and the character panel are the game's own and are left out of frame
            var g = InventoryGui.instance;
            if (g.m_crafting != null) g.m_crafting.gameObject.SetActive(false);
            if (g.m_info != null) g.m_info.gameObject.SetActive(false);
        }

        IEnumerator PhaseV()
        {
            // noon, for this client only (EnvMan's own debug clock), and put back at the end
            bool wasDebug = EnvMan.instance.m_debugTimeOfDay; float wasTime = EnvMan.instance.m_debugTime;
            EnvMan.instance.m_debugTimeOfDay = true; EnvMan.instance.m_debugTime = 0.5f;
            yield return Reset();
            ZeroGroups();
            yield return Sec(1.5f);
            var inv = Inv;
            // light things, so the weight bar is a believable one: eight full stacks at the out-of-the-box 3x
            foreach (var pair in new[] { ("Raspberry", 150), ("Blueberries", 150), ("Mushroom", 150), ("Dandelion", 150), ("Resin", 150), ("Feathers", 150), ("BoneFragments", 150), ("Honey", 150), ("Coins", 2000) })
                GiveItem(inv, pair.Item1, pair.Item2);
            InventoryGui.instance.Show(null);
            yield return Sec(1.0f);
            Declutter();
            yield return Sec(1.5f);
            yield return Shot("01-hero", keepHud: false);

            // the NEW IN picture: the inventory stays open; the setting changes under it
            InventoryGui.instance.Hide();
            yield return Reset();
            GiveItem(Inv, "Raspberry", 150); GiveItem(Inv, "Blueberries", 150); GiveItem(Inv, "Resin", 150);
            InventoryGui.instance.Show(null);
            yield return Sec(1.0f);
            Declutter();
            yield return Sec(1.0f);
            ConfigManager.StackSizeOverrides.Value = "Resin:1000";
            yield return Sec(1.2f);
            GiveItem(Inv, "Resin", 450);
            yield return Sec(1.0f);
            Declutter();
            yield return Sec(1.5f);
            var resin = Held(Inv);
            Check(resin.Length == 1 && resin[0].m_stack == 600, "V1 the picture's premise: one slot holds 600 Resin under a cap of 1000 after a live change", $"{resin.Length} stack(s), {Total(Inv)} Resin, weight {Inv.GetTotalWeight():0.#}");
            yield return Shot("02-live-update", keepHud: false);
            InventoryGui.instance.Hide();
            EnvMan.instance.m_debugTimeOfDay = wasDebug; EnvMan.instance.m_debugTime = wasTime;
            yield return Reset();
        }

        // ------------------------------------------------------------------------------------------ O: a save from the previous version (gate step 10)
        /// <summary>
        /// STACKIT_OLDSAVE_MODE=create (run on the SHIPPED previous version): a character holding 300 Resin, 120 Wood and 777 Coins, and a chest in the
        /// world holding 400 Resin, all under a Resin cap of 1000, saved when the run logs out. =verify (run on the version being released, with that run's
        /// saves copied in): the same world and character load, and every count is still there, though the default cap (150) is lower than both stacks.
        /// </summary>
        IEnumerator PhaseO()
        {
            string mode = Environment.GetEnvironmentVariable("STACKIT_OLDSAVE_MODE") ?? "";
            if (mode == "") yield break;
            string stateFile = System.IO.Path.Combine(saveDir, "stackit-oldsave-state.txt");

            if (mode == "create")
            {
                yield return Reset();
                yield return Put(ConfigManager.StackSizeOverrides, "Resin:1000");
                Inv.RemoveAll();
                GiveItem(Inv, "Resin", 300); GiveItem(Inv, "Wood", 120); GiveItem(Inv, "Coins", 777);
                var player = Player.m_localPlayer;
                Vector3 pos = player.transform.position + player.transform.forward * 4f;
                pos.y = ZoneSystem.instance.GetGroundHeight(pos) + 0.05f;
                var chest = UnityEngine.Object.Instantiate(ZNetScene.instance.GetPrefab("piece_chest_wood"), pos, Quaternion.identity);
                yield return Sec(1.0f);
                var container = chest.GetComponent<Container>();
                GiveItem(container.GetInventory(), "Resin", 400);
                yield return Sec(1.5f);
                System.IO.File.WriteAllText(stateFile, string.Format(IC, "{0} {1} {2}", pos.x, pos.y, pos.z));
                Check(Total(Inv) == 300 && Total(container.GetInventory()) == 400, "O1 the previous version's save is made: 300 Resin held, 400 in a chest, under a cap of 1000", $"held {Total(Inv)}, chest {Total(container.GetInventory())}, built on StackIT {BepInEx.Bootstrap.Chainloader.PluginInfos["wubarrk.stackit"].Metadata.Version}");
                yield return Sec(2.0f);    // the run logs out afterwards, which saves the character and the world
                yield break;
            }

            // verify
            if (!System.IO.File.Exists(stateFile)) { Result("FAIL", "O the old save's state file is missing", stateFile); yield break; }
            var xyz = System.IO.File.ReadAllText(stateFile).Split(' ');
            var saved = new Vector3(float.Parse(xyz[0], IC), float.Parse(xyz[1], IC), float.Parse(xyz[2], IC));
            yield return Sec(4.0f);        // let the zone around the chest load
            Check(Total(Inv) == 300, "O2 the old character loads with all 300 Resin, though this build's cap is lower", $"{Total(Inv)} Resin held, cap now {Cap("Resin")}");
            var wood = Inv.GetAllItems().Where(i => i.m_dropPrefab != null && i.m_dropPrefab.name == "Wood").Sum(i => i.m_stack);
            var coins = Inv.GetAllItems().Where(i => i.m_dropPrefab != null && i.m_dropPrefab.name == "Coins").Sum(i => i.m_stack);
            Check(wood == 120 && coins == 777, "O3 the rest of the old character is intact (120 Wood, 777 Coins)", $"Wood {wood}, Coins {coins}");
            Container found = null;
            yield return WaitFor(() => { found = UnityEngine.Object.FindObjectsByType<Container>(FindObjectsSortMode.None).FirstOrDefault(c => c != null && Vector3.Distance(c.transform.position, saved) < 2f); return found != null; }, 30f);
            Check(found != null, "O4 the old world loads and its chest is where it was left", found != null ? $"chest at {found.transform.position}" : "no chest within 2 m of " + saved);
            if (found != null) Check(Total(found.GetInventory()) == 400, "O5 the chest still holds all 400 Resin, though this build's cap is lower", $"{Total(found.GetInventory())} Resin in the chest, cap now {Cap("Resin")}");
        }

        // ------------------------------------------------------------------------------------------ R: typing
        /// <summary>Counts the log lines StackIT writes about applying and about bad entries.</summary>
        sealed class CountWatch : ILogListener
        {
            internal static int Applies, Warnings;
            public void LogEvent(object sender, LogEventArgs e)
            {
                string t = e.Data?.ToString() ?? "";
                if (t.StartsWith("Applied stack", StringComparison.Ordinal)) Applies++;
                if (t.StartsWith("Stack Size Overrides: ignoring", StringComparison.Ordinal)) Warnings++;
            }
            public void Dispose() { }
        }

        IEnumerator PhaseR()
        {
            yield return Reset();
            var watch = new CountWatch();
            BepInEx.Logging.Logger.Listeners.Add(watch);
            ConfigManager.VerboseLogging.Value = true;
            yield return Sec(1.0f);
            CountWatch.Applies = 0; CountWatch.Warnings = 0;

            const string typed = "Resin:1000";
            for (int i = 1; i <= typed.Length; i++)
            {
                ConfigManager.StackSizeOverrides.Value = typed.Substring(0, i);   // one change per keystroke, a frame apart
                yield return null;
            }
            yield return Sec(1.5f);
            Check(CountWatch.Applies == 1, "R1 ten keystrokes of 'Resin:1000' apply once, after the last one", $"{CountWatch.Applies} apply(s) (0.3.3 swept every item prefab once per keystroke)");
            Check(CountWatch.Warnings == 0, "R2 half-typed text ('R', 'Resin:') logs no parse warning", $"{CountWatch.Warnings} warning(s)");
            Check(Cap("Resin") == 1000, "R3 and the finished value is in force", $"Resin cap {Cap("Resin")}");

            ConfigManager.VerboseLogging.Value = false;
            BepInEx.Logging.Logger.Listeners.Remove(watch);
            yield return Reset();
        }

        // ------------------------------------------------------------------------------------------ H: Harvest All
        static class Fake
        {
            internal static bool Shift, Gamepad;
            internal static bool GetKey(KeyCode key, ref bool __result)
            {
                if (Shift && key == KeyCode.LeftShift) { __result = true; return false; }
                return true;
            }
            internal static bool IsGamepadActive(ref bool __result)
            {
                if (Gamepad) { __result = true; return false; }
                return true;
            }
        }

        static bool Taken(Pickable p) => p == null || p.GetPicked();

        static Pickable Spawn(string prefab, Vector3 pos)
        {
            GameObject go = ZNetScene.instance.GetPrefab(prefab);
            if (go == null) return null;
            pos.y = ZoneSystem.instance.GetGroundHeight(pos) + 0.1f;
            return UnityEngine.Object.Instantiate(go, pos, Quaternion.identity).GetComponent<Pickable>();
        }

        static void Clear(List<Pickable> all) { foreach (var p in all) { if (p != null) { try { ZNetScene.instance.Destroy(p.gameObject); } catch { } } } all.Clear(); }

        IEnumerator PhaseH()
        {
            yield return Reset();
            if (ZNetScene.instance.GetPrefab("Pickable_Dandelion") == null || ZNetScene.instance.GetPrefab("Pickable_Mushroom") == null)
            { Result("SKIP", "H pickables", "Pickable_Dandelion / Pickable_Mushroom are not in this game version"); yield break; }

            var harmony = new Harmony("wubarrk.stackitautotest.fake");
            harmony.Patch(AccessTools.Method(typeof(ZInput), "GetKey", new[] { typeof(KeyCode), typeof(bool) }), prefix: new HarmonyMethod(typeof(Fake), nameof(Fake.GetKey)));
            harmony.Patch(AccessTools.Method(typeof(ZInput), "IsGamepadActive"), prefix: new HarmonyMethod(typeof(Fake), nameof(Fake.IsGamepadActive)));
            ConfigManager.HarvestAllEnabled.Value = true;
            ConfigManager.HarvestAllRadius.Value = 8f;
            ConfigManager.HarvestAllMaxCount.Value = 50;
            ConfigManager.HarvestAllSameTypeOnly.Value = false;
            ConfigManager.HarvestExcludedItems.Value = "";
            ConfigManager.AutoPickupRange.Value = 1f;     // the drops stay on the ground: nothing to vacuum into the test
            yield return Sec(1.0f);

            Player player = Player.m_localPlayer;
            var all = new List<Pickable>();
            Vector3 origin0 = player.transform.position + player.transform.forward * 6f;
            Vector3 side = player.transform.right;

            // plain Use (D4.2) and Shift + Use (D4.1)
            Fake.Shift = false;
            Pickable o = Spawn("Pickable_Dandelion", origin0); all.Add(o);
            var near = Enumerable.Range(1, 5).Select(i => Spawn("Pickable_Dandelion", origin0 + side * i)).ToList(); all.AddRange(near);
            var far = Spawn("Pickable_Dandelion", origin0 + side * 20f); all.Add(far);
            yield return Sec(1.0f);
            o.Interact(player, false, false);
            yield return Sec(1.5f);
            Check(Taken(o) && near.All(p => !Taken(p)), "H1 plain Use picks the one plant, exactly as vanilla", $"origin taken {Taken(o)}, {near.Count(Taken)} of {near.Count} neighbours taken (want 0)");
            Clear(all);

            Fake.Shift = true;
            o = Spawn("Pickable_Dandelion", origin0); all.Add(o);
            near = Enumerable.Range(1, 5).Select(i => Spawn("Pickable_Dandelion", origin0 + side * i)).ToList(); all.AddRange(near);
            far = Spawn("Pickable_Dandelion", origin0 + side * 20f); all.Add(far);
            yield return Sec(1.0f);
            o.Interact(player, false, false);
            yield return Sec(2.0f);
            Check(Taken(o) && near.All(Taken) && !Taken(far), "H2 Shift + Use picks every plant within the radius and leaves the one 20 m away", $"origin {Taken(o)}, {near.Count(Taken)} of {near.Count} within 8 m taken, the far one taken {Taken(far)} (want false)");
            Clear(all);

            // the recursion guard (D4.6): a plant 12 m from the origin is outside the radius, but inside 8 m of a plant that is picked
            o = Spawn("Pickable_Dandelion", origin0); all.Add(o);
            var mid = Spawn("Pickable_Dandelion", origin0 + side * 6f); all.Add(mid);
            var chained = Spawn("Pickable_Dandelion", origin0 + side * 12f); all.Add(chained);
            yield return Sec(1.0f);
            o.Interact(player, false, false);
            yield return Sec(2.0f);
            Check(Taken(mid) && !Taken(chained), "H3 a harvest does not chain: the plant 12 m away stays when a plant 6 m away is picked", $"6 m plant taken {Taken(mid)} (want true), 12 m plant taken {Taken(chained)} (want false)");
            Clear(all);

            // max count (D4.3): nearest first
            ConfigManager.HarvestAllMaxCount.Value = 3;
            yield return Sec(0.8f);
            o = Spawn("Pickable_Dandelion", origin0); all.Add(o);
            near = Enumerable.Range(1, 6).Select(i => Spawn("Pickable_Dandelion", origin0 + side * i)).ToList(); all.AddRange(near);
            yield return Sec(1.0f);
            o.Interact(player, false, false);
            yield return Sec(2.0f);
            Check(Taken(o) && near.Take(3).All(Taken) && near.Skip(3).All(p => !Taken(p)), "H4 Harvest All Max Count 3 takes the origin and the 3 NEAREST, then stops", $"origin {Taken(o)}; at 1,2,3 m taken: {string.Join("", near.Take(3).Select(p => Taken(p) ? "Y" : "n"))}; at 4,5,6 m taken: {string.Join("", near.Skip(3).Select(p => Taken(p) ? "Y" : "n"))} (want YYY / nnn)");
            Clear(all);
            ConfigManager.HarvestAllMaxCount.Value = 50;

            // same type (D4.4) and exclusions (D4.5)
            ConfigManager.HarvestAllSameTypeOnly.Value = true;
            yield return Sec(0.8f);
            o = Spawn("Pickable_Dandelion", origin0); all.Add(o);
            var dand = Enumerable.Range(1, 3).Select(i => Spawn("Pickable_Dandelion", origin0 + side * i)).ToList(); all.AddRange(dand);
            var mush = Enumerable.Range(1, 3).Select(i => Spawn("Pickable_Mushroom", origin0 - side * i)).ToList(); all.AddRange(mush);
            yield return Sec(1.0f);
            o.Interact(player, false, false);
            yield return Sec(2.0f);
            Check(dand.All(Taken) && mush.All(p => !Taken(p)), "H5 Same Type Only takes the dandelions and leaves the mushrooms", $"dandelions taken {dand.Count(Taken)} of {dand.Count}, mushrooms taken {mush.Count(Taken)} of {mush.Count} (want 3 and 0)");
            Clear(all);
            ConfigManager.HarvestAllSameTypeOnly.Value = false;

            ConfigManager.HarvestExcludedItems.Value = "Mushroom";
            yield return Sec(0.8f);
            o = Spawn("Pickable_Dandelion", origin0); all.Add(o);
            dand = Enumerable.Range(1, 3).Select(i => Spawn("Pickable_Dandelion", origin0 + side * i)).ToList(); all.AddRange(dand);
            mush = Enumerable.Range(1, 3).Select(i => Spawn("Pickable_Mushroom", origin0 - side * i)).ToList(); all.AddRange(mush);
            yield return Sec(1.0f);
            o.Interact(player, false, false);
            yield return Sec(2.0f);
            Check(dand.All(Taken) && mush.All(p => !Taken(p)), "H6 Excluded Items keeps the named plant out of a harvest (Mushroom)", $"dandelions taken {dand.Count(Taken)} of {dand.Count}, mushrooms taken {mush.Count(Taken)} of {mush.Count} (want 3 and 0)");
            Clear(all);
            ConfigManager.HarvestExcludedItems.Value = "";

            // switched off
            ConfigManager.HarvestAllEnabled.Value = false;
            yield return Sec(0.8f);
            o = Spawn("Pickable_Dandelion", origin0); all.Add(o);
            near = Enumerable.Range(1, 3).Select(i => Spawn("Pickable_Dandelion", origin0 + side * i)).ToList(); all.AddRange(near);
            yield return Sec(1.0f);
            o.Interact(player, false, false);
            yield return Sec(1.5f);
            Check(Taken(o) && near.All(p => !Taken(p)), "H7 Harvest All off: Shift + Use picks one plant only", $"{near.Count(Taken)} of {near.Count} neighbours taken (want 0)");
            Clear(all);

            // the hover hint (D4.7): shown, follows the key, hidden on a gamepad, hidden when off, never fills an empty prompt
            ConfigManager.HarvestAllEnabled.Value = true;
            Fake.Shift = false;
            string on = PickupManager.AppendHarvestHint("Pick up");
            ConfigManager.HarvestAllModifier.Value = KeyCode.LeftControl;
            string ctrl = PickupManager.AppendHarvestHint("Pick up");
            ConfigManager.HarvestAllModifier.Value = KeyCode.LeftShift;
            Fake.Gamepad = true;
            string pad = PickupManager.AppendHarvestHint("Pick up");
            Fake.Gamepad = false;
            string empty = PickupManager.AppendHarvestHint("");
            ConfigManager.HarvestAllEnabled.Value = false;
            string off = PickupManager.AppendHarvestHint("Pick up");
            ConfigManager.HarvestAllEnabled.Value = true;
            Check(on.Contains("Shift") && ctrl.Contains("Ctrl") && !ctrl.Contains("Shift") && pad == "Pick up" && empty == "" && off == "Pick up",
                "H8 the hover hint shows the key, follows a changed key, and is absent on a gamepad, when off, and on an empty prompt",
                $"on: '{on.Replace("\n", "/")}' | ctrl: '{ctrl.Replace("\n", "/")}' | gamepad: '{pad}' | empty: '{empty}' | off: '{off}'");

            harmony.UnpatchSelf();
            Fake.Shift = false; Fake.Gamepad = false;
            ConfigManager.AutoPickupRange.Value = 2f;
            yield return Reset();
        }
    }
}
