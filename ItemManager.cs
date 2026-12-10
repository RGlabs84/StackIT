using System.Collections.Generic;
using UnityEngine;

namespace StackIT
{
    public static class ItemManager
    {
        private struct BaseValues
        {
            public int StackSize;
            public float Weight;
        }

        // Vanilla values, captured the first time we see a prefab. Everything is always
        // recomputed from these rather than from the live value, so re-applying is idempotent
        // no matter how many times the server pushes a new config.
        private static readonly Dictionary<string, BaseValues> Originals = new Dictionary<string, BaseValues>();

        // One warning per item, so a bad override does not spam the log on every config push.
        private static readonly HashSet<string> WarnedOverrides = new HashSet<string>();

        public static void Apply()
        {
            // A setting that changed a moment ago is parsed here, so the postfixes that call Apply directly
            // never run on lists that are one edit behind.
            ConfigManager.RefreshIfDirty();

            HashSet<string> visited = new HashSet<string>();
            int count = 0;

            if (ObjectDB.instance != null)
            {
                count += ApplyToPrefabs(ObjectDB.instance.m_items, visited);
            }

            // ZNetScene carries item prefabs that never made it into ObjectDB, which is where
            // some mod-added items end up.
            if (ZNetScene.instance != null)
            {
                count += ApplyToPrefabs(ZNetScene.instance.m_prefabs, visited);
            }

            if (count > 0 && ConfigManager.VerboseLogging.Value)
            {
                Plugin.Log.LogInfo(
                    $"Applied stack x{ConfigManager.StackMultiplier.Value} and weight x{ConfigManager.WeightMultiplier.Value}"
                    + $"{ConfigManager.DescribeExtras()} to {count} item prefabs.");
            }

            // The prefabs are only what NEW items copy. Items that already exist keep their own copy of
            // the stack cap and weight, so they are brought up to date here.
            if (count > 0)
            {
                LiveSync.Run();
            }
        }

        private static int ApplyToPrefabs(List<GameObject> prefabs, HashSet<string> visited)
        {
            if (prefabs == null)
            {
                return 0;
            }

            int count = 0;

            foreach (GameObject prefab in prefabs)
            {
                if (prefab == null)
                {
                    continue;
                }

                ItemDrop itemDrop = prefab.GetComponent<ItemDrop>();
                if (itemDrop == null || itemDrop.m_itemData == null || itemDrop.m_itemData.m_shared == null)
                {
                    continue;
                }

                string prefabName = prefab.name;
                if (!visited.Add(prefabName))
                {
                    continue;
                }

                ItemDrop.ItemData.SharedData shared = itemDrop.m_itemData.m_shared;
                BaseValues original = Remember(prefabName, shared);
                ItemCategory category = ItemCategories.Of(shared.m_itemType);

                ApplyStackSize(prefabName, shared, original, category);
                ApplyWeight(prefabName, shared, original, category);
                count++;
            }

            return count;
        }

        private static BaseValues Remember(string prefabName, ItemDrop.ItemData.SharedData shared)
        {
            if (Originals.TryGetValue(prefabName, out BaseValues cached))
            {
                return cached;
            }

            BaseValues original = new BaseValues
            {
                StackSize = shared.m_maxStackSize,
                Weight = shared.m_weight
            };

            Originals[prefabName] = original;
            return original;
        }

        private static void ApplyStackSize(
            string prefabName, ItemDrop.ItemData.SharedData shared, BaseValues original, ItemCategory category)
        {
            // Gear never stacks. Vanilla's Inventory.FindFreeStackItem (1.0.31 Inventory.cs:547) merges by name,
            // quality and world level ONLY, so a merge throws away everything else on the item: durability,
            // style (variant), crafter, custom data. 0.3.3 keeps that rule but no longer treats "does not stack
            // in vanilla" as gear: keys, mead bases, feasts, the Dragon Egg, saddles and the like carry none of
            // those, so they stack to Single Items Stack Size. Hair and beard "items" (Customization) are not
            // carried, and are left alone.
            if (!CanStack(shared, category))
            {
                if (ConfigManager.TryGetStackOverride(prefabName, shared.m_name, out float _)
                    && WarnedOverrides.Add(prefabName))
                {
                    Plugin.Log.LogWarning(
                        $"Stack Size Overrides: \"{prefabName}\" is gear, or has durability or styles, so it was left unstackable.");
                }

                shared.m_maxStackSize = original.StackSize;
                return;
            }

            if (ConfigManager.IsStackExcluded(prefabName, shared.m_name))
            {
                shared.m_maxStackSize = original.StackSize;
                return;
            }

            float target;
            if (ConfigManager.TryGetStackOverride(prefabName, shared.m_name, out float absolute))
                target = absolute;
            else if (original.StackSize <= 1)
                target = ConfigManager.SingleItemsStackSize.Value;   // not multiplied: 3 x 1 would be a pointless 3
            else
                target = original.StackSize * ConfigManager.StackMultiplierFor(prefabName, shared.m_name, category);

            // Clamp before rounding: a typo in an override should not hand Mathf.RoundToInt
            // something larger than an int can hold.
            target = Mathf.Clamp(target, 1f, ConfigManager.MaxStackSize.Value);
            shared.m_maxStackSize = Mathf.RoundToInt(target);
        }

        // What may stack at all. Durability and variants are checked on the item itself, not only by category,
        // so a mod's non-gear item that wears out or comes in styles is protected too.
        private static bool CanStack(ItemDrop.ItemData.SharedData shared, ItemCategory category)
        {
            if (ItemCategories.IsGear(category)) return false;
            if (shared.m_itemType == ItemDrop.ItemData.ItemType.Customization) return false;
            if (shared.m_useDurability) return false;
            if (shared.m_variants > 1) return false;
            return true;
        }

        private static void ApplyWeight(
            string prefabName, ItemDrop.ItemData.SharedData shared, BaseValues original, ItemCategory category)
        {
            if (ConfigManager.IsWeightExcluded(prefabName, shared.m_name))
            {
                shared.m_weight = original.Weight;
                return;
            }

            // An explicit override is taken at face value; neither the minimum-weight floor nor the
            // reduction bonus applies to it.
            if (ConfigManager.TryGetWeightOverride(prefabName, shared.m_name, out float absolute))
            {
                shared.m_weight = Mathf.Max(0f, absolute);
                return;
            }

            // Items that weigh nothing in vanilla stay weightless.
            if (original.Weight <= 0f)
            {
                shared.m_weight = original.Weight;
                return;
            }

            // The bonus sits on top of the multiplier rather than replacing it, so it still moves the
            // categories that have a multiplier of their own, which the global one never reaches.
            float reduced = original.Weight * ConfigManager.WeightMultiplierFor(category) * ConfigManager.WeightBonusFactor;
            shared.m_weight = Mathf.Max(ConfigManager.MinimumItemWeight.Value, reduced);
        }
    }
}
