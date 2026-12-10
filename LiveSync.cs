using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace StackIT
{
    /// <summary>
    /// Brings items that already exist up to date after a setting changes.
    ///
    /// <see cref="ItemManager"/> rewrites the PREFAB's SharedData, which only items created afterwards copy
    /// (Unity copies the serialized SharedData on Instantiate; vanilla points an instance back at the prefab's
    /// only in the editor, ItemDrop.Awake). Every stack already held, stored or lying on the ground keeps the
    /// cap and weight it was born with, and an inventory caches its total weight until Changed() runs.
    /// This writes the two fields StackIT owns into each live copy, and refreshes the cached totals.
    ///
    /// It never replaces the SharedData reference (ObjectDB.m_itemByData is keyed by it), never touches a
    /// stack's count (a cap that goes down keeps the items), and never calls Inventory.Changed on a container
    /// (that would save it to a ZDO this client may not own).
    /// </summary>
    public static class LiveSync
    {
        private static readonly FieldInfo ItemDropInstances = AccessTools.Field(typeof(ItemDrop), "s_instances");
        private static readonly MethodInfo UpdateTotalWeight = AccessTools.Method(typeof(Inventory), "UpdateTotalWeight");

        private static bool _warnedMissing;

        public static void Run()
        {
            if (ItemDropInstances == null || UpdateTotalWeight == null)
            {
                if (!_warnedMissing)
                {
                    _warnedMissing = true;
                    Plugin.Log.LogWarning(
                        "Live update of existing items is off: a game member it needs was not found. "
                        + "New items still follow the settings; held ones update on the next login.");
                }

                return;
            }

            int items = 0;
            int inventories = 0;

            Player player = Player.m_localPlayer;
            if (player != null)
            {
                Inventory own = player.GetInventory();
                if (Refresh(own, ref items))
                {
                    inventories++;
                    // The inventory window and the weight readout redraw from this; it is the player's own
                    // inventory, so nothing is saved by it.
                    if (own.m_onChanged != null)
                    {
                        own.m_onChanged();
                    }
                }
            }

            foreach (Container container in Object.FindObjectsByType<Container>(FindObjectsSortMode.None))
            {
                if (container != null && Refresh(container.GetInventory(), ref items))
                {
                    inventories++;
                }
            }

            List<ItemDrop> drops = ItemDropInstances.GetValue(null) as List<ItemDrop>;
            if (drops != null)
            {
                foreach (ItemDrop drop in drops)
                {
                    if (drop != null && Resync(drop.m_itemData))
                    {
                        items++;
                    }
                }
            }

            if (items > 0 && ConfigManager.VerboseLogging.Value)
            {
                Plugin.Log.LogInfo($"Live update: {items} existing items brought up to date across {inventories} inventories and the dropped items.");
            }
        }

        /// <summary>Resyncs every item of one inventory and recalculates its cached weight. True if anything changed.</summary>
        private static bool Refresh(Inventory inventory, ref int items)
        {
            if (inventory == null)
            {
                return false;
            }

            bool changed = false;
            foreach (ItemDrop.ItemData item in inventory.GetAllItems())
            {
                if (Resync(item))
                {
                    items++;
                    changed = true;
                }
            }

            // Recalculated every time, not only on a change: another mod may have moved the weight too.
            UpdateTotalWeight.Invoke(inventory, null);
            return changed;
        }

        /// <summary>Copies the prefab's current stack cap and weight into one live item. True if either differed.</summary>
        private static bool Resync(ItemDrop.ItemData item)
        {
            if (item == null || item.m_shared == null || item.m_dropPrefab == null)
            {
                return false;
            }

            ItemDrop prototype = item.m_dropPrefab.GetComponent<ItemDrop>();
            if (prototype == null || prototype.m_itemData == null || prototype.m_itemData.m_shared == null)
            {
                return false;
            }

            ItemDrop.ItemData.SharedData source = prototype.m_itemData.m_shared;
            ItemDrop.ItemData.SharedData live = item.m_shared;

            if (ReferenceEquals(source, live))
            {
                return false;
            }

            bool differs = live.m_maxStackSize != source.m_maxStackSize
                || !Mathf.Approximately(live.m_weight, source.m_weight);

            live.m_maxStackSize = source.m_maxStackSize;
            live.m_weight = source.m_weight;
            return differs;
        }
    }
}
