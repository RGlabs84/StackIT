using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace StackIT
{
    [HarmonyPatch]
    public static class Patches
    {
        // Last, so items another mod adds to the ObjectDB in its own postfix of the same method are included.
        [HarmonyPatch(typeof(ObjectDB), "Awake")]
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void ObjectDB_Awake_Postfix()
        {
            ItemManager.Apply();
        }

        [HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void ObjectDB_CopyOtherDB_Postfix()
        {
            ItemManager.Apply();
        }

        [HarmonyPatch(typeof(ZNetScene), "Awake")]
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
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

        // Vanilla's hover text only ever advertises plain Use, so the harvest modifier is invisible
        // until someone reads the config. This puts it on the crosshair where the prompt already is.
        [HarmonyPatch(typeof(Pickable), nameof(Pickable.GetHoverText))]
        [HarmonyPostfix]
        private static void Pickable_GetHoverText_Postfix(ref string __result)
        {
            __result = PickupManager.AppendHarvestHint(__result);
        }

        // A prefix rather than a postfix: a plant with no respawn timer destroys itself the moment
        // it is picked, so by the time a postfix ran the plant under the cursor could already be a
        // dead reference with no transform to search around. Vanilla still picks that one itself,
        // a fraction of a millisecond after the rest of the patch.
        [HarmonyPatch(typeof(Pickable), nameof(Pickable.Interact))]
        [HarmonyPrefix]
        private static void Pickable_Interact_Prefix(Pickable __instance, Humanoid character, bool repeat)
        {
            PickupManager.HarvestArea(__instance, character, repeat);
        }
    }

    /// <summary>9L: StackIT's words go into the game's own dictionary every time the language is set up.</summary>
    [HarmonyPatch(typeof(Localization), nameof(Localization.SetupLanguage))]
    public static class LocalizationSetupLanguage
    {
        [HarmonyPostfix]
        private static void Postfix(Localization __instance, string language)
        {
            StackITLocalization.Apply(__instance, language);
        }
    }

    /// <summary>
    /// Vanilla trims a stack to the item's cap when an inventory or container is loaded:
    /// <c>m_stack = Mathf.Min(stack, m_maxStackSize)</c> in the private Inventory.AddItem(int prefabHash, int stack, ...)
    /// (decompile 1.0.32, Inventory.cs:1073). With stack sizes above vanilla, any moment the cap is lower than the saved
    /// stack, a lowered setting or a load before the settings arrive, deletes the excess. Owner decision, 2026-12-10: items
    /// are kept, never trimmed. The count goes through whole; the cap still decides what may be added to a stack.
    /// </summary>
    [HarmonyPatch]
    public static class KeepStackOnLoad
    {
        private static MethodBase TargetMethod()
        {
            return typeof(Inventory)
                .GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .FirstOrDefault(m =>
                {
                    ParameterInfo[] p = m.GetParameters();
                    return m.Name == "AddItem" && p.Length > 5 && p[0].ParameterType == typeof(int) && p[1].ParameterType == typeof(int);
                });
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo min = AccessTools.Method(typeof(Mathf), nameof(Mathf.Min), new[] { typeof(int), typeof(int) });
            MethodInfo keep = AccessTools.Method(typeof(KeepStackOnLoad), nameof(KeepStack));

            int replaced = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Call && Equals(instruction.operand, min))
                {
                    replaced++;
                    yield return new CodeInstruction(OpCodes.Call, keep);
                }
                else
                {
                    yield return instruction;
                }
            }

            if (replaced != 1)
            {
                Plugin.Log.LogWarning(
                    $"Keep-stack-on-load: expected to change 1 stack clamp in Inventory.AddItem, changed {replaced}. "
                    + "The game may have been updated; a stack above its cap can be trimmed on load.");
            }
        }

        /// <summary>Stands in for Mathf.Min(stack, cap): the stack comes through whole.</summary>
        public static int KeepStack(int stack, int cap)
        {
            return stack;
        }
    }
}
