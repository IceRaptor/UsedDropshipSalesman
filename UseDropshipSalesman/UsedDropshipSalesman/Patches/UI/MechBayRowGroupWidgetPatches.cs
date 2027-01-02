using BattleTech.UI;
using BattleTech.UI.TMProWrapper;
using CustomUnits;
using HBS.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UsedDropshipSalesman.Defs;
using UsedDropshipSalesman.Helper;

namespace UsedDropshipSalesman.Patches.UI
{

    [HarmonyPatch(typeof(MechBayRowGroupWidget), "SetData")]
    [HarmonyPatch([typeof(IMechLabDropTarget), typeof(SimGameState)])]
    [HarmonyAfter("io.mission.customunits")]
    public static class MechBayRowGroupWidget_SetData
    {
        public static void Postfix(MechBayRowGroupWidget __instance, IMechLabDropTarget dropParent, SimGameState sim)
        {
            Mod.Log.Trace?.Log("==== MechBayRowGroupWidget_SetData - entered.");

            if (ModState.UDSMechBay_BayGroupWidget != null && __instance != ModState.UDSMechBay_BayGroupWidget) return; // Nothing to do

            Mod.Log.Trace?.Log($"MBRGW bays count: {__instance.bays.Count()}");

            var currentDropshipId = Mod.ModSaveData.CurrentDropshipId;
            Mod.Log.Info?.Log($"Current dropship is: '{currentDropshipId}' when setting hangarRow data");
            Mod.Config.Dropships.TryGetValue(currentDropshipId, out DropshipConfig config);
            if (config == null)
            {
                Mod.Log.Error?.Log($"Cannot find dropship with id: {currentDropshipId} - this should not happen!");
                return;
            }

            Mod.Log.Trace?.Log("Invoking setData for each hangarRows");
            for (int bayIdx = 0; bayIdx < config.CustomDropship.HangarBays.Count; bayIdx++)
            {
                DropshipHangarRow hangarRow = config.CustomDropship.HangarBays[bayIdx];
                Mod.Log.Debug?.Log($" -- hangarRow: {hangarRow.rowId}  label: '{hangarRow.rowLabel}'  hangarDef: '{hangarRow.hangarRowDef}'  " +
                    $"capacityStat: '{hangarRow.capacityStat}'");
                Mod.Config.Hangars.TryGetValue(hangarRow.hangarRowDef, out UDSHangarRowDef hangarDef);
                Mod.Log.Trace?.Log($" -- hangarDef: {hangarDef?.Description?.Id}  "); // TODO: Log constraints
                MechBayRowWidget mbrw = __instance.bays[bayIdx];

                int currentCapacity = sim.CompanyStats.GetValue<int>(hangarRow.capacityStat);
                Mod.Log.Debug?.Log($" -- currentCapacity: {currentCapacity}");
                mbrw.SetData(dropParent, sim, hangarRow.rowLabel, isUnlocked: currentCapacity > 0, 0, currentCapacity);

                // Disable/remove pods that should not exist
                for (int i = 0; i < mbrw.mechDropSlots.Count(); i++)
                {
                    if (i >= currentCapacity)
                    {
                        mbrw.MechDropSlots[i].gameObject.SetActive(false);
                        mbrw.MechList[i].gameObject.SetActive(false);
                    }
                }

            }

            // Walk active mechs, 

            //            int bayPodIdx = 0;
            //MechBayRowWidget bay0_MBRW = __instance.bays[0];
            //bay0_MBRW.SetData(dropParent, sim, "Bay Alpha", isUnlocked: true, 0, 6);
            //for (int i = 0; i < 6; i++)
            //{
            //    if (!sim.ActiveMechs.TryGetValue(i, out MechDef value))
            //    {
            //        sim.ReadyingMechs.TryGetValue(i, out value);
            //    }
            //    bool inMaintenance = sim.GetWorkOrderEntryForMech(value) != null;
            //    bool isFieldable = MechValidationRules.ValidateMechCanBeFielded(sim, value);
            //    bool hasFieldableWarnings = MechValidationRules.GetMechFieldableWarnings(sim.DataManager, value).Count > 0;
            //    bay0_MBRW.SetMech(bayPodIdx, value, inMaintenance, isFieldable, hasFieldableWarnings);
            //    bay0_MBRW.mechDropSlots[bayPodIdx].gameObject.SetActive(true);
            //    Mod.Log.Trace?.Log($"MBRGW setting podIndex: {bayPodIdx} active");
            //    Mod.Log.Trace?.Log($"MBRGW {bayPodIdx} isActive: {bay0_MBRW.mechDropSlots[bayPodIdx].gameObject.activeInHierarchy}");
            //    bayPodIdx++;
            //}
        }
    }

}
