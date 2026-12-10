using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using ServerSync;
using UnityEngine;

namespace StackIT
{
    public static class ConfigManager
    {
        private const string SectionGeneral = "1 - General";
        private const string SectionStacks = "2 - Settings";
        private const string SectionStackCategories = "3 - Stack Categories";

        // Shares the "3" so both stack-group sections sort side by side without renumbering
        // sections 4 to 7, which would orphan every existing server's saved values.
        private const string SectionStackResources = "3 - Stack Resources";
        private const string SectionWeight = "4 - Weight";
        private const string SectionWeightCategories = "5 - Weight Categories";
        private const string SectionCarryWeight = "6 - Carry Weight";
        private const string SectionPickup = "7 - Pickup";

        private static ConfigSync _configSync;

        public static ConfigEntry<bool> ServerConfigLocked;
        public static ConfigEntry<bool> VerboseLogging;

        public static ConfigEntry<float> StackMultiplier;
        public static ConfigEntry<int> MaxStackSize;
        public static ConfigEntry<int> SingleItemsStackSize;
        public static ConfigEntry<string> StackExcludedItems;
        public static ConfigEntry<string> StackSizeOverrides;
        public static ConfigEntry<string> StackMultiplierOverrides;

        public static ConfigEntry<float> WeightMultiplier;
        public static ConfigEntry<float> WeightReductionBonus;
        public static ConfigEntry<float> MinimumItemWeight;
        public static ConfigEntry<string> WeightExcludedItems;
        public static ConfigEntry<string> WeightOverrides;

        public static ConfigEntry<float> ExtraCarryWeight;

        public static ConfigEntry<float> AutoPickupRange;
        public static ConfigEntry<bool> HarvestAllEnabled;
        public static ConfigEntry<KeyCode> HarvestAllModifier;
        public static ConfigEntry<float> HarvestAllRadius;
        public static ConfigEntry<int> HarvestAllMaxCount;
        public static ConfigEntry<bool> HarvestAllSameTypeOnly;
        public static ConfigEntry<string> HarvestExcludedItems;

        private static readonly Dictionary<ItemCategory, ConfigEntry<float>> StackByCategory =
            new Dictionary<ItemCategory, ConfigEntry<float>>();

        private static readonly Dictionary<ResourceGroup, ConfigEntry<float>> StackByResource =
            new Dictionary<ResourceGroup, ConfigEntry<float>>();

        private static readonly Dictionary<ItemCategory, ConfigEntry<float>> WeightByCategory =
            new Dictionary<ItemCategory, ConfigEntry<float>>();

        private static HashSet<string> _stackExclusions = NewNameSet();
        private static HashSet<string> _weightExclusions = NewNameSet();
        private static Dictionary<string, float> _stackOverrides = NewNameMap();
        private static Dictionary<string, float> _stackMultiplierOverrides = NewNameMap();
        private static Dictionary<string, float> _weightOverrides = NewNameMap();
        private static HashSet<string> _harvestExclusions = NewNameSet();

        public static void Init(ConfigFile config)
        {
            _configSync = new ConfigSync(Plugin.ModGUID)
            {
                DisplayName = Plugin.ModName,
                CurrentVersion = Plugin.ModVersion,
                MinimumRequiredVersion = Plugin.ModVersion,

                // Owner, 2026-12-10: required on both ends. A client without StackIT loads a 1000-stack and
                // clamps it to the vanilla cap (Inventory.AddItem), which deletes items, so it is refused.
                ModRequired = true
            };

            ServerConfigLocked = config.Bind(SectionGeneral, "Lock Configuration", true,
                "If on, the configuration is locked and can be changed by server admins only.");
            _configSync.AddLockingConfigEntry(ServerConfigLocked);

            // A logging switch is a personal choice, not gameplay, so it stays on this machine (hard rule 4).
            VerboseLogging = config.Bind(SectionGeneral, "Verbose Logging", false,
                "Logs a summary every time stack sizes and weights are re-applied. Useful when tuning overrides. Not server-synced.");

            // --- Stacking -----------------------------------------------------------------
            StackMultiplier = Sync(config.Bind(SectionStacks, "Stack Multiplier", 3.0f,
                new ConfigDescription(
                    "Multiplier applied to the base stack size of every item that already stacks in vanilla.",
                    new AcceptableValueRange<float>(0.1f, 100.0f))));

            MaxStackSize = Sync(config.Bind(SectionStacks, "Max Stack Size", 9999,
                new ConfigDescription(
                    "Hard ceiling on any stack size StackIT produces, applied after the multiplier and after any override.",
                    new AcceptableValueRange<int>(1, 99999))));

            SingleItemsStackSize = Sync(config.Bind(SectionStacks, "Single Items Stack Size", 50,
                new ConfigDescription(
                    "Stack size for items that do not stack at all in vanilla - keys, mead bases, feasts, the Dragon Egg, saddles and the like. "
                    + "Gear (weapons, armour, tools) and anything with durability or styles never stacks. 1 = leave them unstackable.",
                    new AcceptableValueRange<int>(1, 99999))));

            StackExcludedItems = Sync(config.Bind(SectionStacks, "Excluded Items", "",
                "Comma-separated prefab names left at their vanilla stack size, e.g. \"Coins, SurtlingCore\". Case-insensitive."));

            StackSizeOverrides = Sync(config.Bind(SectionStacks, "Stack Size Overrides", "",
                "Comma-separated absolute stack sizes that ignore the multiplier, e.g. \"Wood:500, Stone:500\". "
                + "Works on items that do not stack in vanilla too; gear and anything with durability or styles never stacks."));

            StackMultiplierOverrides = Sync(config.Bind(SectionStacks, "Stack Multiplier Overrides", "",
                "Comma-separated per-item stack multipliers, e.g. \"Wood:3, IronOre:2\". Unlike Stack Size Overrides these "
                + "scale the vanilla stack, so 3 turns a stack of 50 into 150 and a stack of 30 into 90. Beats the resource, "
                + "category and global multipliers; Excluded Items and Stack Size Overrides beat this."));

            foreach (ItemCategory category in ItemCategories.Stackable)
            {
                StackByCategory[category] = Sync(config.Bind(SectionStackCategories, category.ToString(), 0f,
                    new ConfigDescription(
                        "Stack multiplier for " + category + ". 0 means use the global Stack Multiplier.",
                        new AcceptableValueRange<float>(0f, 100.0f))));
            }

            foreach (ResourceGroup group in ResourceGroups.All)
            {
                StackByResource[group] = Sync(config.Bind(SectionStackResources, group.ToString(), 0f,
                    new ConfigDescription(
                        "Stack multiplier for " + group + " (" + ResourceGroups.MembersOf(group) + "). "
                        + "0 means use the category multiplier, then the global Stack Multiplier.",
                        new AcceptableValueRange<float>(0f, 100.0f))));
            }

            // --- Weight -------------------------------------------------------------------
            WeightMultiplier = Sync(config.Bind(SectionWeight, "Weight Multiplier", 0.5f,
                new ConfigDescription(
                    "Multiplier applied to the base weight of every item. 1.0 is vanilla; 0.5 halves every weight.",
                    new AcceptableValueRange<float>(0.01f, 10.0f))));

            WeightReductionBonus = Sync(config.Bind(SectionWeight, "Weight Reduction Bonus (%)", 0f,
                new ConfigDescription(
                    "Percentage taken off every item's weight on top of the Weight Multiplier and any category multiplier. "
                    + "25 makes everything 25% lighter than those settings alone; 0 turns the bonus off. "
                    + "Items in Weight Overrides or Excluded Items are exempt, and Minimum Item Weight still applies.",
                    new AcceptableValueRange<float>(0f, 100.0f))));

            MinimumItemWeight = Sync(config.Bind(SectionWeight, "Minimum Item Weight", 0.01f,
                new ConfigDescription(
                    "Floor applied after the multiplier so nothing rounds down to free. Items that weigh nothing in vanilla stay weightless.",
                    new AcceptableValueRange<float>(0f, 10.0f))));

            WeightExcludedItems = Sync(config.Bind(SectionWeight, "Excluded Items", "",
                "Comma-separated prefab names left at their vanilla weight. Case-insensitive."));

            WeightOverrides = Sync(config.Bind(SectionWeight, "Weight Overrides", "",
                "Comma-separated absolute weights that ignore the multiplier and the floor, e.g. \"Wood:0.1, Iron:4\"."));

            foreach (ItemCategory category in ItemCategories.All)
            {
                WeightByCategory[category] = Sync(config.Bind(SectionWeightCategories, category.ToString(), 0f,
                    new ConfigDescription(
                        "Weight multiplier for " + category + ". 0 means use the global Weight Multiplier.",
                        new AcceptableValueRange<float>(0f, 10.0f))));
            }

            // --- Carry weight -------------------------------------------------------------
            ExtraCarryWeight = Sync(config.Bind(SectionCarryWeight, "Extra Carry Weight", 0f,
                new ConfigDescription(
                    "Added to every player's maximum carry weight. 0 leaves the vanilla 300 (plus Megingjord) alone.",
                    new AcceptableValueRange<float>(0f, 5000f))));

            // --- Pickup -------------------------------------------------------------------
            AutoPickupRange = Sync(config.Bind(SectionPickup, "Auto Pickup Range", 2.0f,
                new ConfigDescription(
                    "Radius in metres that loose items are vacuumed in from. Vanilla is 2.",
                    new AcceptableValueRange<float>(1f, 64f))));

            HarvestAllEnabled = Sync(config.Bind(SectionPickup, "Harvest All", true,
                "Holding the modifier key while pressing Use on a plant also picks every other plant nearby."));

            HarvestAllRadius = Sync(config.Bind(SectionPickup, "Harvest All Radius", 8.0f,
                new ConfigDescription(
                    "Radius in metres searched around the plant you picked.",
                    new AcceptableValueRange<float>(1f, 32f))));

            HarvestAllMaxCount = Sync(config.Bind(SectionPickup, "Harvest All Max Count", 50,
                new ConfigDescription(
                    "Most plants one harvest may take, nearest first. Guards against clearing a whole biome by accident.",
                    new AcceptableValueRange<int>(1, 500))));

            HarvestAllSameTypeOnly = Sync(config.Bind(SectionPickup, "Harvest All Same Type Only", false,
                "If on, only plants dropping the same item as the one you picked are harvested."));

            HarvestExcludedItems = Sync(config.Bind(SectionPickup, "Excluded Items", "",
                "Comma-separated names never mass-harvested, e.g. \"Dandelion\". Accepts the dropped item's prefab "
                + "name or the plant's. Case-insensitive."));

            // Which key is held is a matter of taste and of keyboard, so it is deliberately the one
            // setting in the mod the server does not decide.
            HarvestAllModifier = config.Bind(SectionPickup, "Harvest All Modifier", KeyCode.LeftShift,
                "Key held while pressing Use to harvest everything nearby instead of the single plant. Not server-synced.");

            RefreshParsedLists();
        }

        /// <summary>Registers an entry with ServerSync and re-applies the world when it changes.</summary>
        private static ConfigEntry<T> Sync<T>(ConfigEntry<T> entry)
        {
            _configSync.AddConfigEntry(entry);
            entry.SettingChanged += OnSettingChanged;
            return entry;
        }

        // A change is not applied the moment it arrives. Typing "Resin:1000" into a config window fires one change
        // per keystroke, and a joining client receives every synced entry in one go; each one used to re-parse
        // every list and sweep every item prefab. Changes now mark the settings dirty, and Tick applies them once
        // they have been quiet for a moment.
        private const float SettleSeconds = 0.3f;
        private static bool _dirty;
        private static float _dirtyAt;

        private static void OnSettingChanged(object sender, EventArgs args)
        {
            _dirty = true;
            _dirtyAt = Time.unscaledTime;
        }

        /// <summary>Called every frame from the plugin: applies pending changes once they have settled.</summary>
        public static void Tick()
        {
            if (_dirty && Time.unscaledTime - _dirtyAt >= SettleSeconds)
            {
                ItemManager.Apply();
            }
        }

        /// <summary>Re-parses the list settings if any setting changed since they were last read.</summary>
        public static void RefreshIfDirty()
        {
            if (_dirty)
            {
                RefreshParsedLists();
            }
        }

        /// <summary>True on a server, a host, or a client that has not joined: the side whose cfg file is the truth.</summary>
        public static bool IsSourceOfTruth
        {
            get { return _configSync != null && _configSync.IsSourceOfTruth; }
        }

        private static void RefreshParsedLists()
        {
            _dirty = false;

            _stackExclusions = ParseNameList(StackExcludedItems.Value);
            _weightExclusions = ParseNameList(WeightExcludedItems.Value);
            _stackOverrides = ParseOverrides(StackSizeOverrides.Value, "Stack Size Overrides");
            _stackMultiplierOverrides = ParseOverrides(
                StackMultiplierOverrides.Value, "Stack Multiplier Overrides", positiveOnly: true);
            _weightOverrides = ParseOverrides(WeightOverrides.Value, "Weight Overrides");
            _harvestExclusions = ParseNameList(HarvestExcludedItems.Value);
        }

        public static float StackMultiplierFor(ItemCategory category)
        {
            if (StackByCategory.TryGetValue(category, out ConfigEntry<float> entry) && entry.Value > 0f)
            {
                return entry.Value;
            }

            return StackMultiplier.Value;
        }

        /// <summary>
        /// The stack multiplier that applies to one item, most specific setting first: its own entry in
        /// Stack Multiplier Overrides, then its resource group, then its category, then the global one.
        /// A group or category left at 0 hands the decision to the next level down.
        /// </summary>
        public static float StackMultiplierFor(string prefabName, string sharedName, ItemCategory category)
        {
            if (Lookup(_stackMultiplierOverrides, prefabName, sharedName, out float perItem))
            {
                return perItem;
            }

            if (ResourceGroups.TryGet(prefabName, out ResourceGroup group)
                && StackByResource.TryGetValue(group, out ConfigEntry<float> resource)
                && resource.Value > 0f)
            {
                return resource.Value;
            }

            return StackMultiplierFor(category);
        }

        public static float WeightMultiplierFor(ItemCategory category)
        {
            if (WeightByCategory.TryGetValue(category, out ConfigEntry<float> entry) && entry.Value > 0f)
            {
                return entry.Value;
            }

            return WeightMultiplier.Value;
        }

        /// <summary>
        /// The share of an item's weight that survives the Weight Reduction Bonus: exactly 1 with no
        /// bonus, so a server that never touches it computes the same weights as before it existed.
        /// </summary>
        public static float WeightBonusFactor
        {
            get { return 1f - Mathf.Clamp(WeightReductionBonus.Value, 0f, 100f) / 100f; }
        }

        /// <summary>The non-default tuning added in 0.3.0, as a suffix for the verbose summary line.</summary>
        public static string DescribeExtras()
        {
            List<string> parts = new List<string>();

            if (WeightReductionBonus.Value > 0f)
            {
                parts.Add("weight bonus -" + Format(WeightReductionBonus.Value) + "%");
            }

            foreach (ResourceGroup group in ResourceGroups.All)
            {
                float multiplier = StackByResource[group].Value;
                if (multiplier > 0f)
                {
                    parts.Add(group + " stacks x" + Format(multiplier));
                }
            }

            if (_stackMultiplierOverrides.Count > 0)
            {
                parts.Add(_stackMultiplierOverrides.Count + " per-item stack multipliers");
            }

            return parts.Count == 0 ? string.Empty : " (" + string.Join(", ", parts.ToArray()) + ")";
        }

        private static string Format(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static bool IsStackExcluded(string prefabName, string sharedName)
        {
            return Contains(_stackExclusions, prefabName, sharedName);
        }

        public static bool IsWeightExcluded(string prefabName, string sharedName)
        {
            return Contains(_weightExclusions, prefabName, sharedName);
        }

        public static bool IsHarvestExcluded(string itemName, string pickableName)
        {
            return Contains(_harvestExclusions, itemName, pickableName);
        }

        public static bool TryGetStackOverride(string prefabName, string sharedName, out float value)
        {
            return Lookup(_stackOverrides, prefabName, sharedName, out value);
        }

        public static bool TryGetWeightOverride(string prefabName, string sharedName, out float value)
        {
            return Lookup(_weightOverrides, prefabName, sharedName, out value);
        }

        // Both lists accept the prefab name ("Wood") or the shared name token ("$item_wood"),
        // because item dumps and in-game tooltips do not agree on which one you are looking at.
        private static bool Contains(HashSet<string> names, string prefabName, string sharedName)
        {
            return names.Count > 0
                && (names.Contains(prefabName) || (!string.IsNullOrEmpty(sharedName) && names.Contains(sharedName)));
        }

        private static bool Lookup(Dictionary<string, float> map, string prefabName, string sharedName, out float value)
        {
            if (map.Count > 0)
            {
                if (map.TryGetValue(prefabName, out value))
                {
                    return true;
                }

                if (!string.IsNullOrEmpty(sharedName) && map.TryGetValue(sharedName, out value))
                {
                    return true;
                }
            }

            value = 0f;
            return false;
        }

        private static HashSet<string> ParseNameList(string raw)
        {
            HashSet<string> names = NewNameSet();
            if (string.IsNullOrEmpty(raw))
            {
                return names;
            }

            foreach (string entry in raw.Split(','))
            {
                string name = entry.Trim();
                if (name.Length > 0)
                {
                    names.Add(name);
                }
            }

            return names;
        }

        private static Dictionary<string, float> ParseOverrides(string raw, string label, bool positiveOnly = false)
        {
            Dictionary<string, float> map = NewNameMap();
            if (string.IsNullOrEmpty(raw))
            {
                return map;
            }

            foreach (string entry in raw.Split(','))
            {
                string trimmed = entry.Trim();
                if (trimmed.Length == 0)
                {
                    continue;
                }

                int split = trimmed.LastIndexOf(':');
                string name = split > 0 ? trimmed.Substring(0, split).Trim() : string.Empty;
                string number = split > 0 ? trimmed.Substring(split + 1).Trim() : string.Empty;

                // Parse invariant so a config written on one machine reads the same on every other.
                // NaN and infinity parse happily and would otherwise flow through Mathf.Clamp and
                // Mathf.Max untouched, so they are turned away here along with a multiplier of zero or less.
                if (name.Length == 0
                    || !float.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                    || float.IsNaN(value)
                    || float.IsInfinity(value)
                    || (positiveOnly && value <= 0f))
                {
                    Plugin.Log.LogWarning(
                        $"{label}: ignoring \"{trimmed}\" (expected \"PrefabName:Value\"{(positiveOnly ? ", above 0" : string.Empty)}).");
                    continue;
                }

                map[name] = value;
            }

            return map;
        }

        private static HashSet<string> NewNameSet()
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        private static Dictionary<string, float> NewNameMap()
        {
            return new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        }
    }
}
