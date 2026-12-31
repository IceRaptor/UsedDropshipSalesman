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

            UIHelper.UpdateHangerConfig(config, __instance.sim);
        }
    }

    [HarmonyPatch(typeof(MechBayPanel), "SetData")]
    [HarmonyPatch([typeof(List<MechComponentRef>)])]
    [HarmonyAfter("io.mission.customunits")]
    public static class MechBayPanel_SetData
    {

        internal static bool initialized = false;

        public static void Postfix(MechBayPanel __instance, List<MechComponentRef> inventory)
        {
            Mod.Log.Trace?.Log("==== MechBayPanel_SetData - entered.");

            if (initialized) return;

            var currentDropshipId = Mod.ModSaveData.CurrentDropshipId;
            Mod.Log.Info?.Log($"Current dropship is: '{currentDropshipId}', updating hanger config.");
            Mod.Config.Dropships.TryGetValue(currentDropshipId, out DropshipConfig config);
            if (config == null)
            {
                Mod.Log.Error?.Log($"Cannot find dropship with id: {currentDropshipId} - this should not happen!");
                return;
            }

            Mod.Log.Trace?.Log("Building new MBPanel");
            var panel_2 = UnityEngine.Object.Instantiate(__instance.bayGroupWidget.transform.gameObject);
            panel_2.transform.localPosition = new Vector3(
                panel_2.transform.localPosition.x,
                panel_2.transform.localPosition.y + 150,
                0 // Do not initialize to panel_2.transform.localPosition.z, which is set by HBS to -4900. 
                );
            panel_2.gameObject.name = "UDS_MECHBAY_PANEL";
            panel_2.transform.parent = __instance.bayGroupWidget.transform.parent;
            panel_2.transform.localPosition = __instance.bayGroupWidget.transform.localPosition; // 50, -31, 0
            panel_2.transform.localScale = __instance.bayGroupWidget.transform.localScale; // 1, 1, 1
            MechBayRowGroupWidget panel_2_MBRGW = panel_2.GetComponent<MechBayRowGroupWidget>();
            int i = 0;
            MechBayRowWidget mbrw_0 = null;
            foreach (MechBayRowWidget mbrw in panel_2_MBRGW.Bays)
            {
                if (i ==0) { mbrw_0 = mbrw; }
                mbrw.gameObject.name = $"panel_2_mbrw_{i}";
                i++;
            }
            RectTransform panel_2_RT = panel_2.GetComponent<RectTransform>();

            // Create bays 4, 5, 6
            Mod.Log.Trace?.Log("Building Bay 4");
            var mbrw_4 = UnityEngine.Object.Instantiate(mbrw_0);
            mbrw_4.name = "panel_2_mbrw_4";
            mbrw_4.transform.parent = mbrw_0.transform.parent;
            panel_2_MBRGW.Bays.AddItem(mbrw_4);

            Mod.Log.Trace?.Log("Building Bay 5");
            var mbrw_5 = UnityEngine.Object.Instantiate(mbrw_0);
            mbrw_5.name = "panel_2_mbrw_5";
            mbrw_5.transform.parent = mbrw_0.transform.parent;
            panel_2_MBRGW.Bays.AddItem(mbrw_5);

            Mod.Log.Trace?.Log("Building Bay 6");
            var mbrw_6 = UnityEngine.Object.Instantiate(mbrw_0);
            mbrw_6.name = "panel_2_mbrw_6";
            mbrw_6.transform.parent = mbrw_0.transform.parent;
            panel_2_MBRGW.Bays.AddItem(mbrw_6);


            //panel_2_RT.anchoredPosition = new(46, -235);

            GameObject layoutBaysGO = panel_2.FindFirstChildNamed("layout_bays");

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
            viewportRT.sizeDelta = new(712, 456); // TODO: Pull from Panel values
            viewportRT.localPosition = Vector3.zero;

            // Move layout-bays under the new viewport 
            layoutBaysGO.transform.parent = hangarBaysViewportGO.transform;
            layoutBaysGO.transform.localPosition = Vector3.zero;
            // NOTE: LayoutBays.sizeDelta controls the 'scrollable size'. Needs computed based upon # of bays on the ship

            Mod.Log.Trace?.Log("Updating scrollRect");
            ScrollRect baysScrollRectScrolLRect = hangarBaysScrollGO.AddComponent<ScrollRect>();
            baysScrollRectScrolLRect.content = layoutBaysGO.GetComponent<RectTransform>();
            baysScrollRectScrolLRect.viewport = hangarBaysViewportGO.GetComponent<RectTransform>();
            baysScrollRectScrolLRect.horizontal = false;
            baysScrollRectScrolLRect.vertical = true;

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
            Mod.Log.Debug?.Log($"scrollbarComp == null ? {scrollbarComp == null}");
            RectTransform scrollbarRT = scrollBarPrefabGO.GetComponent<RectTransform>();
            scrollbarRT.sizeDelta = new(6, 1);
            scrollbarRT.localPosition = new(402, 0, 0);

            baysScrollRectScrolLRect.verticalScrollbar = scrollbarComp;

            // Disable the base panel
            __instance.bayGroupWidget.enabled = false;
            initialized = true;
        }
    }
}
