namespace StackIT
{
    /// <summary>
    /// The handful of buckets a server admin actually wants to tune separately,
    /// mapped from Valheim's twenty-odd <see cref="ItemDrop.ItemData.ItemType"/> values.
    /// </summary>
    public enum ItemCategory
    {
        Materials,
        Consumables,
        Ammo,
        Trophies,
        Fish,
        Misc,
        Weapons,
        Armor,
        Tools
    }

    public static class ItemCategories
    {
        /// <summary>Categories StackIT is allowed to resize stacks for.</summary>
        public static readonly ItemCategory[] Stackable =
        {
            ItemCategory.Materials,
            ItemCategory.Consumables,
            ItemCategory.Ammo,
            ItemCategory.Trophies,
            ItemCategory.Fish,
            ItemCategory.Misc
        };

        /// <summary>Every category, in config display order.</summary>
        public static readonly ItemCategory[] All =
        {
            ItemCategory.Materials,
            ItemCategory.Consumables,
            ItemCategory.Ammo,
            ItemCategory.Trophies,
            ItemCategory.Fish,
            ItemCategory.Misc,
            ItemCategory.Weapons,
            ItemCategory.Armor,
            ItemCategory.Tools
        };

        public static ItemCategory Of(ItemDrop.ItemData.ItemType type)
        {
            switch (type)
            {
                case ItemDrop.ItemData.ItemType.Material:
                    return ItemCategory.Materials;

                case ItemDrop.ItemData.ItemType.Consumable:
                    return ItemCategory.Consumables;

                case ItemDrop.ItemData.ItemType.Ammo:
                case ItemDrop.ItemData.ItemType.AmmoNonEquipable:
                    return ItemCategory.Ammo;

                case ItemDrop.ItemData.ItemType.Trophy:
                    return ItemCategory.Trophies;

                case ItemDrop.ItemData.ItemType.Fish:
                    return ItemCategory.Fish;

                case ItemDrop.ItemData.ItemType.OneHandedWeapon:
                case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
                case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
                case ItemDrop.ItemData.ItemType.Bow:
                case ItemDrop.ItemData.ItemType.Shield:
                case ItemDrop.ItemData.ItemType.Torch:
                case ItemDrop.ItemData.ItemType.Attach_Atgeir:
                    return ItemCategory.Weapons;

                case ItemDrop.ItemData.ItemType.Helmet:
                case ItemDrop.ItemData.ItemType.Chest:
                case ItemDrop.ItemData.ItemType.Legs:
                case ItemDrop.ItemData.ItemType.Hands:
                case ItemDrop.ItemData.ItemType.Shoulder:
                case ItemDrop.ItemData.ItemType.Utility:
                case ItemDrop.ItemData.ItemType.Trinket:
                    return ItemCategory.Armor;

                case ItemDrop.ItemData.ItemType.Tool:
                    return ItemCategory.Tools;

                default:
                    return ItemCategory.Misc;
            }
        }

        /// <summary>
        /// Gear is never made to stack. Vanilla's <c>Inventory.FindFreeStackItem</c> matches on
        /// name and quality only, so merging two of these would silently discard one item's
        /// durability. Weight is still adjusted for them.
        /// </summary>
        public static bool IsGear(ItemCategory category)
        {
            return category == ItemCategory.Weapons
                || category == ItemCategory.Armor
                || category == ItemCategory.Tools;
        }
    }
}
