using System.Collections.Generic;
using UnityEngine;

namespace StackIT
{
    /// <summary>
    /// Area harvesting. Holding the modifier key while pressing Use on a <see cref="Pickable"/>
    /// picks every other plant within a radius instead of just the one under the cursor.
    /// </summary>
    public static class PickupManager
    {
        // Every plant the sweep picks re-enters Pickable.Interact, which re-enters this method.
        // Without the guard the first bush would sweep, each bush it picked would sweep again,
        // and the whole meadow would come down in one keypress.
        private static bool _sweeping;

        // Scratch buffers. A sweep runs on a keypress, never per frame, but a berry patch can put
        // a few hundred colliders through here and there is no reason to reallocate every time.
        private static readonly HashSet<Pickable> Seen = new HashSet<Pickable>();
        private static readonly List<Pickable> Targets = new List<Pickable>();

        public static void HarvestArea(Pickable origin, Humanoid character, bool repeat)
        {
            // `repeat` is the held-Use path, which fires every 0.2s. Only the initial press sweeps.
            if (_sweeping || repeat || origin == null || !ConfigManager.HarvestAllEnabled.Value)
            {
                return;
            }

            // Server-side and remote players never sweep: the local player is the only one whose
            // keyboard we can read, and the only one whose inventory the drops are headed for.
            Player player = character as Player;
            if (player == null || player != Player.m_localPlayer)
            {
                return;
            }

            if (!ZInput.GetKey(ConfigManager.HarvestAllModifier.Value))
            {
                return;
            }

            // Vanilla refuses to pick a plant that is already taken or out of season, so a harvest
            // aimed at one does nothing either.
            if (origin.GetPicked() || origin.GetEnabled != 1)
            {
                return;
            }

            Vector3 center = origin.transform.position;
            float radius = ConfigManager.HarvestAllRadius.Value;

            Collect(origin, center, radius);

            int max = ConfigManager.HarvestAllMaxCount.Value;
            int picked = 0;

            _sweeping = true;
            try
            {
                foreach (Pickable pickable in Targets)
                {
                    if (picked >= max)
                    {
                        break;
                    }

                    pickable.Interact(character, false, false);
                    picked++;
                }
            }
            finally
            {
                _sweeping = false;
            }

            // Silently stopping at the cap would read as "that is everything there was", so say so.
            if (Targets.Count > max)
            {
                // Local to this player (never sent to another), so it is a token in the player's own language (9L).
                character.Message(
                    MessageHud.MessageType.TopLeft,
                    Localization.instance.Localize("$stackit_harvested_of", picked.ToString(), Targets.Count.ToString()));
            }

            if (ConfigManager.VerboseLogging.Value && picked > 0)
            {
                Plugin.Log.LogInfo($"Harvest All: picked {picked} pickables within {radius}m of {Utils.GetPrefabName(origin.gameObject)}.");
            }

            Targets.Clear();
            Seen.Clear();
        }

        /// <summary>
        /// Adds the "Shift + Use" line to a plant's hover text, in the same idiom vanilla uses for
        /// its own modifier prompts (see the saddle's "$KEY_AltPlace + $KEY_Use" hint).
        /// </summary>
        public static string AppendHarvestHint(string hoverText)
        {
            // Vanilla returns an empty string for a plant that is already picked or out of season,
            // and it is that emptiness that stops the prompt drawing at all. Never fill it in.
            if (string.IsNullOrEmpty(hoverText) || !ConfigManager.HarvestAllEnabled.Value)
            {
                return hoverText;
            }

            // The modifier is a keyboard key, so it means nothing to someone on a pad. Vanilla drops
            // its own bracketed hints the same way when a gamepad is active.
            if (ZInput.IsGamepadActive())
            {
                return hoverText;
            }

            return hoverText + Localization.instance.Localize(
                "\n[<color=yellow><b>" + KeyLabel(ConfigManager.HarvestAllModifier.Value) + " + $KEY_Use</b></color>] $stackit_harvest_all");
        }

        /// <summary>Turns a KeyCode into something worth reading on the crosshair.</summary>
        private static string KeyLabel(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.LeftShift:
                case KeyCode.RightShift:
                    return "$stackit_key_shift";

                case KeyCode.LeftControl:
                case KeyCode.RightControl:
                    return "$stackit_key_ctrl";

                case KeyCode.LeftAlt:
                case KeyCode.RightAlt:
                    return "$stackit_key_alt";

                default:
                    return key.ToString();
            }
        }

        /// <summary>Fills <see cref="Targets"/> with the harvestable plants around <paramref name="center"/>, nearest first.</summary>
        private static void Collect(Pickable origin, Vector3 center, float radius)
        {
            Targets.Clear();
            Seen.Clear();

            // Every layer, triggers included: pickables sit on several different layers and the
            // small ones (mushrooms, thistle) are trigger colliders.
            Collider[] hits = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Collide);

            foreach (Collider hit in hits)
            {
                if (hit == null)
                {
                    continue;
                }

                // The collider is often on a child of the Pickable root, e.g. the mesh that
                // m_hideWhenPicked switches off.
                Pickable pickable = hit.GetComponentInParent<Pickable>();

                // The plant under the cursor is left out: this runs in a prefix, so vanilla picks it itself right after.
                if (pickable == null || pickable == origin || !Seen.Add(pickable))
                {
                    continue;
                }

                if (CanHarvest(pickable, origin))
                {
                    Targets.Add(pickable);
                }
            }

            // Nearest first, so hitting the cap takes the plants around your feet rather than an
            // arbitrary slice of the sphere.
            Targets.Sort((a, b) =>
                (a.transform.position - center).sqrMagnitude.CompareTo((b.transform.position - center).sqrMagnitude));
        }

        private static bool CanHarvest(Pickable pickable, Pickable origin)
        {
            // GetEnabled is 1 only for a plant that is currently in season and not already taken.
            if (pickable.GetPicked() || pickable.GetEnabled != 1)
            {
                return false;
            }

            // Interact would refuse and print "$hud_itemstucktar" once per plant, so a tar pit
            // would bury the message hud. Skip them quietly instead.
            if (pickable.m_tarPreventsPicking)
            {
                Floating floating = pickable.GetComponent<Floating>();
                if (floating != null && floating.IsInTar())
                {
                    return false;
                }
            }

            string item = ItemName(pickable);
            string plant = Utils.GetPrefabName(pickable.gameObject);

            if (ConfigManager.IsHarvestExcluded(item, plant))
            {
                return false;
            }

            return !ConfigManager.HarvestAllSameTypeOnly.Value || item == ItemName(origin);
        }

        private static string ItemName(Pickable pickable)
        {
            return pickable.m_itemPrefab != null
                ? Utils.GetPrefabName(pickable.m_itemPrefab)
                : Utils.GetPrefabName(pickable.gameObject);
        }
    }
}
