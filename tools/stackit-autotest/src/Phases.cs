// The checks. Every one states what it claims and the numbers it saw, so a reader can judge it without the log.
// A "FAIL" on the shipped 0.3.3 package for L, K and G is the EXPECTED proof of the bug; on 0.4.0 they must PASS.
using System;
using System.Collections;
using System.Linq;
using BepInEx.Configuration;
using StackIT;
using UnityEngine;

namespace StackITAutoTest
{
    public partial class AutoTest
    {
        const string Item = "Resin";

        static Inventory Inv => Player.m_localPlayer.GetInventory();
        static ItemDrop.ItemData.SharedData Proto => ObjectDB.instance.GetItemPrefab(Item).GetComponent<ItemDrop>().m_itemData.m_shared;

        static ItemDrop.ItemData[] Held(Inventory inv) =>
            inv.GetAllItems().Where(i => i.m_dropPrefab != null && i.m_dropPrefab.name == Item).ToArray();

        static int Total(Inventory inv) => Held(inv).Sum(i => i.m_stack);

        static void Give(Inventory inv, int amount) =>
            inv.AddItem(Item, amount, 1, 0, 0L, "", new Vector2i(-1, -1), false);

        /// <summary>Every setting back to the defaults, the inventory emptied, and a moment for the change to settle.</summary>
        static IEnumerator Reset()
        {
            ConfigManager.StackMultiplier.Value = 3f;
            ConfigManager.MaxStackSize.Value = 9999;
            ConfigManager.SingleItemsStackSize.Value = 50;
            ConfigManager.StackSizeOverrides.Value = "";
            ConfigManager.StackMultiplierOverrides.Value = "";
            ConfigManager.StackExcludedItems.Value = "";
            ConfigManager.WeightMultiplier.Value = 0.5f;
            ConfigManager.WeightReductionBonus.Value = 0f;
            ConfigManager.MinimumItemWeight.Value = 0.01f;
            ConfigManager.WeightOverrides.Value = "";
            ConfigManager.WeightExcludedItems.Value = "";
            ConfigManager.ExtraCarryWeight.Value = 0f;
            ConfigManager.AutoPickupRange.Value = 2f;
            ConfigManager.HarvestAllEnabled.Value = true;
            ConfigManager.HarvestAllRadius.Value = 8f;
            ConfigManager.HarvestAllMaxCount.Value = 50;
            ConfigManager.HarvestAllSameTypeOnly.Value = false;
            ConfigManager.HarvestExcludedItems.Value = "";
            ConfigManager.HarvestAllModifier.Value = KeyCode.LeftShift;
            ConfigManager.VerboseLogging.Value = false;
            ZeroGroups();
            Inv.RemoveAll();
            yield return Sec(1.2f);
        }

        /// <summary>Changes one setting, as a config window or the server would, and waits for it to settle.</summary>
        static IEnumerator Set<T>(ConfigEntry<T> entry, T value)
        {
            entry.Value = value;
            yield return Sec(1.2f);
        }

        static bool Near(float a, float b, float tol = 0.02f) => Mathf.Abs(a - b) <= tol;

        // ------------------------------------------------------------------------------------------ L: live change
        IEnumerator PhaseL()
        {
            yield return Reset();
            Give(Inv, 100);
            var held = Held(Inv);
            Check(held.Length == 1 && held[0].m_stack == 100, "L0 100 Resin held in one stack", $"{held.Length} stack(s), {Total(Inv)} Resin");
            if (held.Length != 1) yield break;
            var mine = held[0];

            // The premise the fix rests on: a held item has its OWN copy of the shared data, not the prefab's.
            Result("INFO", "L0 premise: the held item's SharedData is its own copy", ReferenceEquals(mine.m_shared, Proto) ? "it IS the prefab's (unexpected)" : "it is a separate copy (as the code reading said)");
            Check(mine.m_shared.m_maxStackSize == Proto.m_maxStackSize, "L1 a new stack has the prefab's cap", $"held cap {mine.m_shared.m_maxStackSize}, prefab cap {Proto.m_maxStackSize}");
            int cap0 = Proto.m_maxStackSize;

            // The owner's case: Stack Size Overrides = Resin:1000.
            yield return Set(ConfigManager.StackSizeOverrides, "Resin:1000");
            Check(Proto.m_maxStackSize == 1000, "L2 the override reaches the prefab (what 0.3.3 already did)", $"prefab cap {cap0} -> {Proto.m_maxStackSize}");
            Check(mine.m_shared.m_maxStackSize == 1000, "L3 the override reaches the stack ALREADY HELD, no relog", $"held cap {mine.m_shared.m_maxStackSize} (want 1000)");

            Give(Inv, 200);
            held = Held(Inv);
            Check(held.Length == 1 && held[0].m_stack == 300, "L4 more Resin joins the same stack up to the new cap", $"{held.Length} stack(s) of {string.Join("+", held.Select(h => h.m_stack.ToString()))} (want one of 300)");

            // A chest: the container's items.
            GameObject chest = null;
            Container container = null;
            try
            {
                var prefab = ZNetScene.instance.GetPrefab("piece_chest_wood");
                Vector3 pos = Player.m_localPlayer.transform.position + Player.m_localPlayer.transform.forward * 3f + Vector3.up;
                chest = UnityEngine.Object.Instantiate(prefab, pos, Quaternion.identity);
                container = chest.GetComponent<Container>();
            }
            catch (Exception e) { Result("SKIP", "L5 chest", "could not create a chest: " + e.Message); }
            if (container != null)
            {
                yield return Sec(1f);
                Give(container.GetInventory(), 100);
                yield return Set(ConfigManager.StackSizeOverrides, "Resin:400");
                var inChest = Held(container.GetInventory());
                Check(inChest.Length == 1 && inChest[0].m_shared.m_maxStackSize == 400, "L5 a stack in a chest follows the change", $"chest cap {(inChest.Length > 0 ? inChest[0].m_shared.m_maxStackSize : -1)} (want 400)");
                ZNetScene.instance.Destroy(chest);
            }

            // A drop on the ground: instantiated from the prefab like every real drop, so it carries its own copy.
            GameObject dropObj = null;
            try
            {
                Vector3 pos = Player.m_localPlayer.transform.position + Player.m_localPlayer.transform.forward * 3f + Vector3.up;
                dropObj = UnityEngine.Object.Instantiate(ObjectDB.instance.GetItemPrefab(Item), pos, Quaternion.identity);
            }
            catch (Exception e) { Result("SKIP", "L6 ground drop", "could not drop one: " + e.Message); }
            if (dropObj != null)
            {
                yield return Sec(0.5f);
                yield return Set(ConfigManager.StackSizeOverrides, "Resin:250");
                var drop = dropObj.GetComponent<ItemDrop>();
                Check(drop != null && drop.m_itemData.m_shared.m_maxStackSize == 250, "L6 an item on the ground follows the change", $"drop cap {(drop != null ? drop.m_itemData.m_shared.m_maxStackSize : -1)} (want 250)");
                ZNetScene.instance.Destroy(dropObj);
            }

            // Back to nothing set: the held stack must go back to the multiplier's size.
            yield return Set(ConfigManager.StackSizeOverrides, "");
            Check(mine.m_shared.m_maxStackSize == cap0, "L7 clearing the override brings the held stack back", $"held cap {mine.m_shared.m_maxStackSize} (want {cap0})");
            yield return Shot("L-held-resin");
        }

        // ------------------------------------------------------------------------------------------ K: a cap goes down
        IEnumerator PhaseK()
        {
            yield return Reset();
            yield return Set(ConfigManager.StackSizeOverrides, "Resin:1000");
            Give(Inv, 300);
            var held = Held(Inv);
            Check(held.Length == 1 && held[0].m_stack == 300, "K0 300 Resin held in one stack under a cap of 1000", $"{held.Length} stack(s) of {string.Join("+", held.Select(h => h.m_stack.ToString()))}");

            yield return Set(ConfigManager.StackSizeOverrides, "Resin:150");
            held = Held(Inv);
            Check(Total(Inv) == 300, "K1 lowering the cap to 150 keeps all 300 Resin (nothing trimmed or deleted)", $"{Total(Inv)} Resin held (want 300)");
            Check(held.Length > 0 && held.All(h => h.m_shared.m_maxStackSize == 150), "K2 the held stack now has the lower cap, so it takes no more", $"caps {string.Join(",", held.Select(h => h.m_shared.m_maxStackSize.ToString()))} (want 150)");

            // Save the inventory as the game does and load it into a fresh one: vanilla trims to the cap here.
            var pkg = new ZPackage();
            Inv.Save(pkg);
            pkg.SetPos(0);
            var fresh = new Inventory("stackit-test", null, Inv.GetWidth(), Inv.GetHeight());
            fresh.Load(pkg);
            Check(Total(fresh) == 300, "K3 a save and load keeps all 300 under the lower cap (vanilla trims to 150)", $"{Total(fresh)} Resin after the load (want 300)");

            // Over the old cap, then the new one back up: still nothing lost.
            yield return Set(ConfigManager.StackSizeOverrides, "Resin:1000");
            Check(Total(Inv) == 300, "K4 raising the cap again loses nothing", $"{Total(Inv)} Resin held (want 300)");
        }

        // ------------------------------------------------------------------------------------------ G: weight
        IEnumerator PhaseG()
        {
            yield return Reset();
            Give(Inv, 100);
            float w0 = Inv.GetTotalWeight();
            float each = Proto.m_weight;
            Check(w0 > 0f, "G0 100 Resin weigh something", $"total {w0:0.###}, {each:0.####} each (multiplier 0.5)");

            yield return Set(ConfigManager.WeightReductionBonus, 50f);
            float w1 = Inv.GetTotalWeight();
            Check(Near(w1, w0 * 0.5f, Mathf.Max(0.05f, w0 * 0.02f)), "G1 Weight Reduction Bonus 50 halves what is ALREADY HELD (the owner's case)", $"total {w0:0.###} -> {w1:0.###} (want about {w0 * 0.5f:0.###})");
            float summed = Inv.GetAllItems().Sum(i => i.GetWeight());
            Check(Near(Inv.GetTotalWeight(), summed, 0.02f), "G2 the inventory's cached total equals the sum of its items", $"cached {Inv.GetTotalWeight():0.###}, summed {summed:0.###}");

            yield return Set(ConfigManager.WeightMultiplier, 1.0f);
            float w2 = Inv.GetTotalWeight();
            Check(Near(w2, w0, Mathf.Max(0.05f, w0 * 0.02f)), "G3 Weight Multiplier 0.5 -> 1.0 (with the 50 bonus) is back to the start", $"total {w2:0.###} (want about {w0:0.###})");

            yield return Set(ConfigManager.WeightOverrides, Item + ":0.2");
            float w3 = Inv.GetTotalWeight();
            Check(Near(w3, 20f, 0.2f), "G4 a Weight Override of 0.2 each weighs the 100 Resin at 20", $"total {w3:0.###} (want 20)");

            yield return Set(ConfigManager.WeightOverrides, "");
            yield return Set(ConfigManager.WeightReductionBonus, 0f);
            yield return Set(ConfigManager.WeightMultiplier, 0.5f);
            float w4 = Inv.GetTotalWeight();
            Check(Near(w4, w0, Mathf.Max(0.05f, w0 * 0.02f)), "G5 everything cleared is back to the start", $"total {w4:0.###} (want about {w0:0.###})");
        }

        // ------------------------------------------------------------------------------------------ T: 9L in game
        static readonly string[] Languages = { "English", "German", "French", "Spanish", "Portuguese_Brazilian", "Russian", "Polish", "Chinese", "Korean", "Japanese" };

        IEnumerator PhaseT()
        {
            Localization loc = Localization.instance;
            string was = loc.GetSelectedLanguage();
            string dir = Environment.GetEnvironmentVariable("STACKIT_AUTOTEST_TRANSLATIONS");
            if (string.IsNullOrEmpty(dir) || !System.IO.Directory.Exists(dir)) { Result("SKIP", "T translations", "STACKIT_AUTOTEST_TRANSLATIONS is not set: the repo's JSON is the reference"); yield break; }

            var english = FlatJson.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "English", "stackit.json")));
            foreach (string lang in Languages)
            {
                loc.SetLanguage(lang);          // the game settings' own path: clears the cache, then SetupLanguage
                yield return Sec(0.3f);
                var words = FlatJson.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(dir, lang, "stackit.json")));
                var bad = new System.Collections.Generic.List<string>();
                foreach (var kv in english)
                {
                    string want = words.TryGetValue(kv.Key, out string w) && !string.IsNullOrEmpty(w) ? w : kv.Value;
                    string got = loc.Localize("$" + kv.Key);
                    if (kv.Key == "stackit_harvested_of") { want = want.Replace("$1", "3").Replace("$2", "50"); got = loc.Localize("$" + kv.Key, "3", "50"); }
                    if (got != want || got.Contains("[stackit_")) bad.Add($"{kv.Key}: '{got}' (want '{want}')");
                }
                Check(bad.Count == 0, $"T {lang}: {english.Count} tokens read back exactly as in the repo's JSON", bad.Count == 0 ? $"'{loc.Localize("$stackit_harvest_all")}' / '{loc.Localize("$stackit_harvested_of", "3", "50")}'" : string.Join(" | ", bad));

                // the words as the player sees them: the hover text a plant gets
                string hint = StackIT.PickupManager.AppendHarvestHint("Pick up");
                string hintWord = words.TryGetValue("stackit_harvest_all", out string hw) && !string.IsNullOrEmpty(hw) ? hw : english["stackit_harvest_all"];
                Check(hint.Contains(hintWord) && !hint.Contains("$stackit") && !hint.Contains("[stackit_"), $"T {lang}: the hover hint on a plant is in {lang}", hint.Replace("\n", " / "));
            }

            loc.SetLanguage(was);
            yield return Sec(0.3f);
            Check(loc.GetSelectedLanguage() == was, "T the language is put back", $"{loc.GetSelectedLanguage()} (was {was})");
        }

        // ------------------------------------------------------------------------------------------ C and P
        IEnumerator PhaseC()
        {
            yield return Reset();
            float baseMax = Player.m_localPlayer.GetMaxCarryWeight();
            yield return Set(ConfigManager.ExtraCarryWeight, 150f);
            float now = Player.m_localPlayer.GetMaxCarryWeight();
            Check(Near(now, baseMax + 150f, 0.5f), "C1 Extra Carry Weight 150 adds 150 to the limit, live", $"{baseMax:0.#} -> {now:0.#} (want {baseMax + 150f:0.#})");
        }

        IEnumerator PhaseP()
        {
            yield return Reset();
            yield return Set(ConfigManager.AutoPickupRange, 5f);
            yield return Sec(1f);
            Check(Near(Player.m_localPlayer.m_autoPickupRange, 5f, 0.01f), "P1 Auto Pickup Range 5 reaches the player, live", $"player range {Player.m_localPlayer.m_autoPickupRange:0.##} (want 5)");
            yield return Set(ConfigManager.AutoPickupRange, 2f);
        }
    }
}
