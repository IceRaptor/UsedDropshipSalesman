using BattleTech;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UsedDropshipSalesman.Helper;

namespace UsedDropshipSalesman.Patches
{
    [HarmonyPatch(typeof(DropshipGameLogic.SavedDropshipFlybySpawn), "Spawn")]
    [HarmonyPatch([typeof(Transform), typeof(bool), typeof(bool), typeof(DropshipAnimationStyle)])]
    static class DropshipGameLogic_SavedDropshipFlybySpawn_Spawn
    {
        static void Postfix(DropshipGameLogic.SavedDropshipFlybySpawn __instance, DropshipGameLogic __result)
        {
            Mod.Log.Trace?.Log("==== DropshipGameLogic_SavedDropshipFlybySpawn_Spawn::POSTFIX");

            // Try to identify the Team; only fire for player team
            Team dropshipTeam = __instance.Combat.ItemRegistry.GetItemByGUID<Team>(__instance.TeamDefinitionGUID);
            if (dropshipTeam == null || !(dropshipTeam.IsLocalPlayer)) return; // Nothing to do

            Mod.Log.Debug?.Log($"DropshipGameLogic_SavedDropshipFlybySpawn_Spawn invoked for team: '{dropshipTeam?.Name}'  isLocalPlayer: {dropshipTeam.IsLocalPlayer}");
            var currentDropshipId = Mod.ModSaveData.CurrentDropshipId;
            Mod.Config.Dropships.TryGetValue(currentDropshipId, out DropshipConfig config);
            if (config == null)
            {
                Mod.Log.Error?.Log($"Cannot find dropship with id: {currentDropshipId} - this should not happen!");
                return;
            }

            // Do not process for the Argo or Leopard asset bundles
            if (!config.CustomDropship.Visuals.AssetBundleId.StartsWith("HBS_"))
            {
                DropshipHelper.OverlayCombatMeshes(config, __result.transform.gameObject);

                if (config.CustomDropship.Visuals.CombatVisuals != null)
                {

                    if (config.CustomDropship.Visuals.CombatVisuals.VerticalLanding)
                    {
                        __result.dropshipAnimationStyle = DropshipAnimationStyle.Vertical;
                    }

                    if (ModState.CombatDropshipRootGO != null)
                    {
                        ModState.CombatDropshipRootGO.transform.localPosition = config.CustomDropship.Visuals.CombatVisuals.LocalPositionV;
                        ModState.CombatDropshipRootGO.transform.localScale = config.CustomDropship.Visuals.CombatVisuals.LocalScaleV;
                        ModState.CombatDropshipRootGO.transform.localEulerAngles = config.CustomDropship.Visuals.CombatVisuals.LocalRotationEulerV;
                    }
                }
            }
        }
    }

    [HarmonyPatch(typeof(DropshipGameLogic), "ShowDropshipBasedOnAnimationState")]
    [HarmonyPatch([])]
    static class DropshipGameLogic_ShowDropshipBasedOnAnimationState
    {
        static void Postfix(DropshipGameLogic __instance)
        {
            Mod.Log.Trace?.Log("==== DropshipGameLogic.ShowDropshipBasedOnAnimationState::POSTFIX");

            if (ModState.CombatDropshipRootGO == null) return; // Nothing to do

            if (__instance.currentAnimationState == DropshipAnimationState.OffScreen || __instance.currentAnimationState == DropshipAnimationState.INVALID_UNSET)
            {
                Mod.Log.Trace?.Log("Disabling CombatDropshipGO because animation set is offscreen or unset");
                ModState.CombatDropshipRootGO.SetActive(false);
            }
            else
            {
                Mod.Log.Trace?.Log("Enabling CombatDropshipGO");
                ModState.CombatDropshipRootGO.SetActive(true);
            }
                
        }
    }
}
