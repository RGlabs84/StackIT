using System;
using System.Collections.Generic;

namespace StackIT
{
    /// <summary>
    /// Finer buckets than <see cref="ItemCategory"/> for the bulk resources an admin wants at different
    /// stack sizes. Wood and metal are both "Materials" to the game, but wood is bulk and metal is
    /// scarce, and one Materials multiplier cannot tell them apart.
    /// </summary>
    public enum ResourceGroup
    {
        Wood,
        Stone,
        Metal,
        Leather
    }

    public static class ResourceGroups
    {
        /// <summary>Every group, in config display order.</summary>
        public static readonly ResourceGroup[] All =
        {
            ResourceGroup.Wood,
            ResourceGroup.Stone,
            ResourceGroup.Metal,
            ResourceGroup.Leather
        };

        // Prefab names exactly as the game spells them. Metal is the smelter and blast furnace chain:
        // every ore and scrap they take and every bar they give back, including the pre-Ashlands
        // Flametal pair that is still in the ObjectDB. Nails, chains and hooks are components rather
        // than raw metal and are left out on purpose. Anything not listed here, modded items included,
        // is still reachable through the "Stack Multiplier Overrides" list.
        private static readonly Dictionary<ResourceGroup, string[]> Members =
            new Dictionary<ResourceGroup, string[]>
            {
                {
                    ResourceGroup.Wood,
                    new[] { "Wood", "FineWood", "RoundLog", "YggdrasilWood", "ElderBark", "Blackwood", "Frostwood" }
                },
                {
                    ResourceGroup.Stone,
                    new[] { "Stone", "Grausten", "BlackMarble" }
                },
                {
                    ResourceGroup.Metal,
                    new[]
                    {
                        "CopperOre", "CopperScrap", "Copper",
                        "TinOre", "Tin",
                        "BronzeScrap", "Bronze",
                        "IronOre", "IronScrap", "Iron",
                        "SilverOre", "Silver",
                        "BlackMetalScrap", "BlackMetal",
                        "FlametalOreNew", "FlametalNew", "FlametalOre", "Flametal",
                        "GoldOre", "Gold"
                    }
                },
                {
                    ResourceGroup.Leather,
                    new[]
                    {
                        "LeatherScraps", "Leatherstraps", "DeerHide", "TrollHide", "WolfPelt", "LoxPelt",
                        "MooseHide", "BjornHide", "SealHide", "ScaleHide", "AskHide"
                    }
                }
            };

        private static readonly Dictionary<string, ResourceGroup> ByPrefab = BuildIndex();

        /// <summary>Looks a prefab up by name, case-insensitively like every other list in the mod.</summary>
        public static bool TryGet(string prefabName, out ResourceGroup group)
        {
            return ByPrefab.TryGetValue(prefabName, out group);
        }

        /// <summary>The group's prefab names as one line, so a config description can say what is in it.</summary>
        public static string MembersOf(ResourceGroup group)
        {
            return string.Join(", ", Members[group]);
        }

        private static Dictionary<string, ResourceGroup> BuildIndex()
        {
            Dictionary<string, ResourceGroup> index =
                new Dictionary<string, ResourceGroup>(StringComparer.OrdinalIgnoreCase);

            foreach (KeyValuePair<ResourceGroup, string[]> entry in Members)
            {
                foreach (string prefabName in entry.Value)
                {
                    index[prefabName] = entry.Key;
                }
            }

            return index;
        }
    }
}
