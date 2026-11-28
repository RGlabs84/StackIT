using HarmonyLib;
using UnityEngine;

namespace StackIT
{
    [HarmonyPatch]
    public static class Patches
    {
        [HarmonyPatch(typeof(ObjectDB), "Awake")]
        [HarmonyPostfix]
        private static void ObjectDB_Awake_Postfix()
        {
            ItemManager.Apply();
        }

        [HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
        [HarmonyPostfix]
        private static void ObjectDB_CopyOtherDB_Postfix()
        {
            ItemManager.Apply();
        }

        [HarmonyPatch(typeof(ZNetScene), "Awake")]
        [HarmonyPostfix]
        private static void ZNetScene_Awake_Postfix()
        {
            ItemManager.Apply();
        }

        // Carry weight is a method rather than a field on the prefab, so the extra allowance is
        // added here. This is the same call the encumbrance check and the inventory readout use.
        [HarmonyPatch(typeof(Player), nameof(Player.GetMaxCarryWeight))]
        [HarmonyPostfix]
        private static void Player_GetMaxCarryWeight_Postfix(ref float __result)
        {
            float extra = ConfigManager.ExtraCarryWeight.Value;
            if (extra > 0f)
            {
                __result = Mathf.Max(1f, __result + extra);
            }
        }

        // The vacuum radius is a plain field on the player, read fresh on every sweep, so writing it
        // here keeps it correct without caring when the player was spawned or what else touched it.
        [HarmonyPatch(typeof(Player), "AutoPickup")]
        [HarmonyPrefix]
        private static void Player_AutoPickup_Prefix(Player __instance)
        {
            __instance.m_autoPickupRange = ConfigManager.AutoPickupRange.Value;
        }

        // A prefix rather than a postfix: a plant with no respawn timer destroys itself the moment
        // it is picked, so by the time a postfix ran the plant under the cursor could already be a
        // dead reference with no transform to search around. Vanilla still picks that one itself,
        // a fraction of a millisecond after the rest of the patch.
        // Vanilla's hover text only ever advertises plain Use, so the harvest modifier is invisible
        // until someone reads the config. This puts it on the crosshair where the prompt already is.
        [HarmonyPatch(typeof(Pickable), nameof(Pickable.GetHoverText))]
        [HarmonyPostfix]
        private static void Pickable_GetHoverText_Postfix(ref string __result)
        {
            __result = PickupManager.AppendHarvestHint(__result);
        }

        [HarmonyPatch(typeof(Pickable), nameof(Pickable.Interact))]
        [HarmonyPrefix]
        private static void Pickable_Interact_Prefix(Pickable __instance, Humanoid character, bool repeat)
        {
            PickupManager.HarvestArea(__instance, character, repeat);
        }
    }
}
