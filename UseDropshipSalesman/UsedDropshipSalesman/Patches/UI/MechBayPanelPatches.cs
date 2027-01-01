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


    [HarmonyPatch(typeof(MechBayPanel), "Init")]
    [HarmonyAfter("io.mission.customunits")]
    public static class MechBayPanel_Init
    {

        public static void Postfix(MechBayPanel __instance)
        {
            Mod.Log.Trace?.Log("==== MechBayPanel_Init - entered.");

            if (ModState.UDSMechBay_BayGroupWidget?.gameObject != null) return;

            var currentDropshipId = Mod.ModSaveData.CurrentDropshipId;
            Mod.Log.Info?.Log($"Current dropship is: '{currentDropshipId}', updating hanger config.");
            Mod.Config.Dropships.TryGetValue(currentDropshipId, out DropshipConfig config);
            if (config == null)
            {
                Mod.Log.Error?.Log($"Cannot find dropship with id: {currentDropshipId} - this should not happen!");
                return;
            }

            Mod.Log.Trace?.Log("Building new MBPanel");
            var udsMechBay_BayGroupWidgetGO = UnityEngine.Object.Instantiate(__instance.bayGroupWidget.transform.gameObject);
            udsMechBay_BayGroupWidgetGO.transform.localPosition = new Vector3(
                udsMechBay_BayGroupWidgetGO.transform.localPosition.x,
                udsMechBay_BayGroupWidgetGO.transform.localPosition.y + 150,
                0 // Do not initialize to panel_2.transform.localPosition.z, which is set by HBS to -4900. 
                );
            udsMechBay_BayGroupWidgetGO.gameObject.name = "UDS_MECHBAY_PANEL";
            udsMechBay_BayGroupWidgetGO.transform.parent = __instance.bayGroupWidget.transform.parent;
            udsMechBay_BayGroupWidgetGO.transform.localPosition = __instance.bayGroupWidget.transform.localPosition; // 50, -31, 0
            udsMechBay_BayGroupWidgetGO.transform.localScale = __instance.bayGroupWidget.transform.localScale; // 1, 1, 1
            MechBayRowGroupWidget udsMechBay_BayGroupWidget = udsMechBay_BayGroupWidgetGO.GetComponent<MechBayRowGroupWidget>();
            int i = 0;
            MechBayRowWidget mbrw_0 = null;
            foreach (MechBayRowWidget mbrw in udsMechBay_BayGroupWidget.Bays)
            {
                if (i ==0) { mbrw_0 = mbrw; }
                mbrw.gameObject.name = $"panel_2_mbrw_{i}";
                i++;
            }
            RectTransform panel_2_RT = udsMechBay_BayGroupWidgetGO.GetComponent<RectTransform>();

            // Create bays 4, 5, 6
            List<MechBayRowWidget> newBays = [];
            newBays.AddRange(udsMechBay_BayGroupWidget.bays);

            Mod.Log.Trace?.Log("Building Bay 4");
            var mbrw_4 = UnityEngine.Object.Instantiate(mbrw_0);
            mbrw_4.name = "panel_2_mbrw_4";
            mbrw_4.transform.parent = mbrw_0.transform.parent;
            newBays.Add(mbrw_4);

            Mod.Log.Trace?.Log("Building Bay 5");
            var mbrw_5 = UnityEngine.Object.Instantiate(mbrw_0);
            mbrw_5.name = "panel_2_mbrw_5";
            mbrw_5.transform.parent = mbrw_0.transform.parent;
            newBays.Add(mbrw_5);

            Mod.Log.Trace?.Log("Building Bay 6");
            var mbrw_6 = UnityEngine.Object.Instantiate(mbrw_0);
            mbrw_6.name = "panel_2_mbrw_6";
            mbrw_6.transform.parent = mbrw_0.transform.parent;
            newBays.Add(mbrw_6);

            udsMechBay_BayGroupWidget.bays = [.. newBays];
            Mod.Log.Trace?.Log($"udsMechBay_BayGroupWidget.bays count: {udsMechBay_BayGroupWidget.bays.Count()}");

            //panel_2_RT.anchoredPosition = new(46, -235);
            GameObject layoutBaysGO = udsMechBay_BayGroupWidgetGO.FindFirstChildNamed("layout_bays");

            Mod.Log.Trace?.Log("Building UDS-HANGAR-BAY-SCROLL");
            GameObject hangarBaysScrollGO = new("UDS-HANGAR-BAY-SCROLL");
            hangarBaysScrollGO.transform.parent = layoutBaysGO.transform.parent;
            hangarBaysScrollGO.AddComponent<RectTransform>();
            hangarBaysScrollGO.AddComponent<CanvasRenderer>();
            hangarBaysScrollGO.AddComponent<NestedPrefabAnchor>();
            hangarBaysScrollGO.tag = "NestedPrefabParent";

            Image scrollImageComp = hangarBaysScrollGO.AddComponent<Image>(); // TODO: REMOVE - TESTING ONLY
            scrollImageComp.color = Color.red;
            RectTransform scrollRT = hangarBaysScrollGO.GetComponent<RectTransform>();
            scrollRT.sizeDelta = new(712, 456); // TODO: Pull from Panel values
            scrollRT.localPosition = Vector3.zero;

            Mod.Log.Trace?.Log("Building UDS-HANGAR-BAY-VIEWPORT");
            GameObject hangarBaysViewportGO = new("UDS-HANGAR-BAY-VIEWPORT");
            hangarBaysViewportGO.transform.parent = hangarBaysScrollGO.transform;
            hangarBaysViewportGO.AddComponent<RectTransform>();
            hangarBaysViewportGO.AddComponent<CanvasRenderer>();
            hangarBaysViewportGO.AddComponent<RectTransform>();
            Image viewportImageComp = hangarBaysViewportGO.AddComponent<Image>(); // TODO: REMOVE - TESTING ONLY
            viewportImageComp.color = Color.yellow;
            RectTransform viewportRT = hangarBaysViewportGO.GetComponent<RectTransform>();
            viewportRT.sizeDelta = new(712, 456); // TODO: Pull from Panel values - size for scrollbar?
            viewportRT.localPosition = Vector3.zero;

            // Move layout-bays under the new viewport 
            layoutBaysGO.name = "UDS-HANGAR-BAY-CONTENT";
            layoutBaysGO.transform.parent = hangarBaysViewportGO.transform;
            layoutBaysGO.transform.localPosition = Vector3.zero;
            RectTransform layoutBaysRT = layoutBaysGO.GetComponent<RectTransform>();
            layoutBaysRT.sizeDelta = new(layoutBaysRT.sizeDelta.x, layoutBaysRT.sizeDelta.y + 400); // TODO: Adjust this to the actual scrollable size eventually
            // NOTE: LayoutBays.sizeDelta controls the 'scrollable size'. Needs computed based upon # of bays on the ship

            Mod.Log.Trace?.Log("Updating scrollRect");
            ScrollRect baysScrollRectScrolLRect = hangarBaysScrollGO.AddComponent<ScrollRect>();
            baysScrollRectScrolLRect.content = layoutBaysGO.GetComponent<RectTransform>();
            baysScrollRectScrolLRect.viewport = hangarBaysViewportGO.GetComponent<RectTransform>();
            baysScrollRectScrolLRect.horizontal = false;
            baysScrollRectScrolLRect.vertical = true;
            baysScrollRectScrolLRect.verticalNormalizedPosition = 1; // Attempt to default 

            Mod.Log.Debug?.Log($"Prefab 'uixPrfIndc_SIM_scrollBar-Element' exists in cache? : {__instance.dataManager.IsPrefabInPool("uixPrfIndc_SIM_scrollBar-Element")}");
            GameObject scrollBarPrefabGO = __instance.DataManager.PooledInstantiate(
                "uixPrfIndc_SIM_scrollBar-Element", 
                BattleTechResourceType.UIModulePrefabs,
                hangarBaysScrollGO.transform.position,
                hangarBaysScrollGO.transform.rotation,
                hangarBaysScrollGO.transform
                );
            Mod.Log.Debug?.Log($"scrollBarPrefabGO == null ? {scrollBarPrefabGO == null}");
            Mod.Log.Debug?.Log($"scrollBarPrefabGO.parent.name: {scrollBarPrefabGO?.transform?.parent?.name}");
            Scrollbar scrollbarComp = scrollBarPrefabGO?.GetComponent<Scrollbar>();
            scrollbarComp.value = 1; // Forces this to the top value
            Mod.Log.Debug?.Log($"scrollbarComp == null ? {scrollbarComp == null}");
            RectTransform scrollbarRT = scrollBarPrefabGO.GetComponent<RectTransform>();
            scrollbarRT.sizeDelta = new(6, 1);
            scrollbarRT.localPosition = new(402, 0, 0);

            baysScrollRectScrolLRect.verticalScrollbar = scrollbarComp;

            ModState.UDSMechBay_BayGroupWidget = udsMechBay_BayGroupWidget;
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
                Mod.Log.Trace?.Log($"  mbrw: {mbrw.bayLabel}  has start: {mbrw.baySlotStart}  end: {mbrw.baySlotEnd}");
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
