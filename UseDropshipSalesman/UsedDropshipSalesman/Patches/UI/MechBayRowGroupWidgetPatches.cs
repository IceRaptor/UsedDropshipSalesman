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
            
            int bayPodIdx = 0;
            MechBayRowWidget bay0_MBRW = __instance.bays[0];
            bay0_MBRW.SetData(dropParent, sim, "Bay Alpha", isUnlocked: true, 0, 6);
            for (int i = 0; i < 6; i++)
            {
                if (!sim.ActiveMechs.TryGetValue(i, out MechDef value))
                {
                    sim.ReadyingMechs.TryGetValue(i, out value);
                }
                bool inMaintenance = sim.GetWorkOrderEntryForMech(value) != null;
                bool isFieldable = MechValidationRules.ValidateMechCanBeFielded(sim, value);
                bool hasFieldableWarnings = MechValidationRules.GetMechFieldableWarnings(sim.DataManager, value).Count > 0;
                bay0_MBRW.SetMech(bayPodIdx, value, inMaintenance, isFieldable, hasFieldableWarnings);
                bay0_MBRW.mechDropSlots[bayPodIdx].gameObject.SetActive(true);
                Mod.Log.Trace?.Log($"MBRGW setting podIndex: {bayPodIdx} active");
                Mod.Log.Trace?.Log($"MBRGW {bayPodIdx} isActive: {bay0_MBRW.mechDropSlots[bayPodIdx].gameObject.activeInHierarchy}");
                bayPodIdx++;
            }

            __instance.bays[1].SetData(dropParent, sim, "Bay Beta", isUnlocked: true, 0, 5);
            __instance.bays[2].SetData(dropParent, sim, "Bay Gamma", isUnlocked: true, 0, 4);
            __instance.bays[3].SetData(dropParent, sim, "Bay Delta", isUnlocked: true, 0, 3);
            __instance.bays[4].SetData(dropParent, sim, "Bay Echo", isUnlocked: true, 0, 2);
            __instance.bays[5].SetData(dropParent, sim, "Bay Gamma", isUnlocked: false, 0, 1);

        }
    }

}
