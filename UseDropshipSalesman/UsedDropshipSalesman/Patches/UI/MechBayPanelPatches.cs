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


    [HarmonyPatch(typeof(MechBayPanel), "Init")]
    [HarmonyAfter("io.mission.customunits")]
    public static class MechBayPanel_Init
    {

        public static void Postfix(MechBayPanel __instance)
        {
            Mod.Log.Trace?.Log("==== MechBayPanel_Init - entered.");

            if (ModState.UDSMechBay_BayGroupWidget?.gameObject != null) return;
            else
            {
                ModState.UDSMechBay_BayGroupWidget = HangarHelper.BuildUDSMechBayPanel(__instance.bayGroupWidget, __instance.DataManager);
            }

            var currentDropshipId = Mod.ModSaveData.CurrentDropshipId;
            Mod.Log.Info?.Log($"Current dropship is: '{currentDropshipId}', updating hanger config.");
            Mod.Config.Dropships.TryGetValue(currentDropshipId, out DropshipConfig config);
            if (config == null)
            {
                Mod.Log.Error?.Log($"Cannot find dropship with id: {currentDropshipId} - this should not happen!");
                return;
            }

            Mod.Log.Trace?.Log("Configuring hangarRows");
            MechBayRowWidget originalMBRW = ModState.UDSMechBay_BayGroupWidget.Bays[0];
            List<MechBayRowWidget> newBays = [];
            foreach (DropshipHangarRow hangarRow in config.CustomDropship.HangarBays)
            {
                Mod.Log.Trace?.Log($"Creating hangarRow: {hangarRow.rowId}  label: '{hangarRow.rowLabel}'  hangarDef: '{hangarRow.hangarRowDef}'  capacityStat: {hangarRow.capacityStat}");
                var mbrw = UnityEngine.Object.Instantiate(originalMBRW);
                mbrw.transform.parent = originalMBRW.transform.parent;
                mbrw.name = ModConsts.UI_MECHBAY_ROW_GROUP_WIDGET_GO_NAME_PREFIX + hangarRow.rowLabel;
                RectTransform mbrw_RT = mbrw.GetComponent<RectTransform>();
                mbrw_RT.localScale = Vector3.one;

                newBays.Add(mbrw);
            }

            // DESTROY ALL THE ORIGINAL MBRWS
            Mod.Log.Trace?.Log("Deleting cloned originals");
            List<MechBayRowWidget> clonedMBRW = [.. ModState.UDSMechBay_BayGroupWidget.Bays];
            foreach (MechBayRowWidget mbrw in clonedMBRW)
            {
                GameObject.DestroyImmediate(mbrw);
            }
            Mod.Log.Trace?.Log("Attaching new bays to MechBayPanel");
            ModState.UDSMechBay_BayGroupWidget.bays = [.. newBays];

            // UI_MECHBAY_ROW_GROUP_WIDGET_GO_NAME_PREFIX

            //int i = 0;
            //MechBayRowWidget mbrw_0 = null;
            //foreach (MechBayRowWidget mbrw in udsMechBay_BayGroupWidget.Bays)
            //{
            //    if (i ==0) { mbrw_0 = mbrw; }
            //    mbrw.gameObject.name = $"panel_2_mbrw_{i}";
            //    i++;
            //}
            //RectTransform panel_2_RT = udsMechBay_BayGroupWidgetGO.GetComponent<RectTransform>();

            //List<MechBayRowWidget> newBays = [];
            //newBays.AddRange(udsMechBay_BayGroupWidget.bays);

            //Mod.Log.Trace?.Log("Building Bay 4");
            //var mbrw_4 = UnityEngine.Object.Instantiate(mbrw_0);
            //mbrw_4.name = "panel_2_mbrw_4";
            //mbrw_4.transform.parent = mbrw_0.transform.parent;
            //newBays.Add(mbrw_4);
            //RectTransform mbrw_4_RT = mbrw_4.GetComponent<RectTransform>();
            //mbrw_4_RT.localScale = Vector3.one;

            //udsMechBay_BayGroupWidget.bays = [.. newBays];
            //Mod.Log.Trace?.Log($"udsMechBay_BayGroupWidget.bays count: {udsMechBay_BayGroupWidget.bays.Count()}");

            //panel_2_RT.anchoredPosition = new(46, -235);

            // Resize the inner layout 
            if (config.CustomDropship.HangarBays.Count > 3)
            {
                // Need to scale the content panel to the size of the bays
                GameObject contentGO = ModState.UDSMechBay_BayGroupWidget.gameObject.FindFirstChildNamed(ModConsts.UI_MECHBAY_SCROLLBAR_CONTENT_GO_NAME);
                RectTransform contentRT = contentGO.GetComponent<RectTransform>();

                int yPaddingPerBay = 120; // pixels
                int totalYPadding = config.CustomDropship.HangarBays.Count * yPaddingPerBay;
                Mod.Log.Trace?.Log($"Setting content size to: '{contentRT.sizeDelta.x}, {totalYPadding}'");
                contentRT.sizeDelta = new(contentRT.sizeDelta.x, totalYPadding);
            }
                        
        }
    }

    [HarmonyPatch(typeof(MechBayPanel), "RefreshData")]
    [HarmonyAfter("io.mission.customunits")]
    public static class MechBayPanel_RefreshData
    {
        public static void Postfix(MechBayPanel __instance, bool resetFilters)
        {
            Mod.Log.Trace?.Log("==== MechBayPanel_RefreshData - entered.");

            ModState.UDSMechBay_BayGroupWidget?.SetData(__instance, __instance.sim);
        }
    }

    [HarmonyPatch(typeof(MechBayPanel), "SetData")]
    [HarmonyPatch([typeof(List<MechComponentRef>)])]
    [HarmonyAfter("io.mission.customunits")]
    public static class MechBayPanel_SetData
    {
        public static void Postfix(MechBayPanel __instance, List<MechComponentRef> inventory)
        {
            Mod.Log.Trace?.Log("==== MechBayPanel_SetData - entered.");

            ModState.UDSMechBay_BayGroupWidget?.SetData(__instance, __instance.sim);

            Mod.Log.Trace?.Log(" --- Iterating rows and pods ");
            foreach (MechBayRowWidget mbrw in ModState.UDSMechBay_BayGroupWidget.Bays)
            {
                Mod.Log.Trace?.Log($"  mbrw: '{mbrw.bayLabel.text}'  has start: {mbrw.baySlotStart}  end: {mbrw.baySlotEnd}");
                foreach (MechBayDragDropSlot mbdds in mbrw.MechDropSlots)
                {
                    Mod.Log.Trace?.Log($"    mbdds slotIdx: {mbdds.slotIdx}");
                }
            }
        }
    }

    [HarmonyPatch(typeof(MechBayPanel), "ViewBays")]
    [HarmonyAfter("io.mission.customunits")]
    public static class MechBayPanel_ViewBays
    {
        public static void Postfix(MechBayPanel __instance)
        {
            Mod.Log.Trace?.Log("==== MechBayPanel_ViewBays - entered.");

            var currentDropshipId = Mod.ModSaveData.CurrentDropshipId;
            Mod.Log.Info?.Log($"Current dropship is: '{currentDropshipId}', updating hanger config.");
            Mod.Config.Dropships.TryGetValue(currentDropshipId, out DropshipConfig config);
            if (config == null)
            {
                Mod.Log.Error?.Log($"Cannot find dropship with id: {currentDropshipId} - this should not happen!");
                return;
            }

            //UIHelper.UpdateHangerConfig(config, __instance.sim);
            ModState.UDSMechBay_BayGroupWidget.gameObject.SetActive(true);
            __instance.bayGroupWidget.gameObject.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(MechBayPanel), "ViewInventory")]
    [HarmonyAfter("io.mission.customunits")]
    public static class MechBayPanel_ViewInventory
    {
        public static void Postfix(MechBayPanel __instance)
        {
            Mod.Log.Trace?.Log("==== MechBayPanel_ViewInventory - entered.");

            var currentDropshipId = Mod.ModSaveData.CurrentDropshipId;
            Mod.Log.Info?.Log($"Current dropship is: '{currentDropshipId}', updating hanger config.");
            Mod.Config.Dropships.TryGetValue(currentDropshipId, out DropshipConfig config);
            if (config == null)
            {
                Mod.Log.Error?.Log($"Cannot find dropship with id: {currentDropshipId} - this should not happen!");
                return;
            }

            ModState.UDSMechBay_BayGroupWidget.gameObject.SetActive(false);
            __instance.bayGroupWidget.gameObject.SetActive(false);

            //UIHelper.UpdateHangerConfig(config, __instance.sim);
        }
    }

    [HarmonyPatch(typeof(MechBayPanel), "ViewMechStorage")]
    [HarmonyAfter("io.mission.customunits")]
    public static class MechBayPanel_ViewMechStorage
    {
        public static void Postfix(MechBayPanel __instance)
        {
            Mod.Log.Trace?.Log("==== MechBayPanel_ViewMechStorage - entered.");

            var currentDropshipId = Mod.ModSaveData.CurrentDropshipId;
            Mod.Log.Info?.Log($"Current dropship is: '{currentDropshipId}', updating hanger config.");
            Mod.Config.Dropships.TryGetValue(currentDropshipId, out DropshipConfig config);
            if (config == null)
            {
                Mod.Log.Error?.Log($"Cannot find dropship with id: {currentDropshipId} - this should not happen!");
                return;
            }

            ModState.UDSMechBay_BayGroupWidget.gameObject.SetActive(false);
            __instance.bayGroupWidget.gameObject.SetActive(false);
            //UIHelper.UpdateHangerConfig(config, __instance.sim);
        }
    }
}
