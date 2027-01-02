using BattleTech.Data;
using BattleTech.Save.SaveGameStructure;
using BattleTech.UI;
using HBS.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace UsedDropshipSalesman.Helper
{
    internal class HangarHelper
    {
        internal const string ScrollBarPrefab = "uixPrfIndc_SIM_scrollBar-Element";

        internal static MechBayRowGroupWidget BuildUDSMechBayPanel(MechBayRowGroupWidget hbsMechBayGroupWidget, DataManager dataManager)
        {
            Mod.Log.Trace?.Log("Building UDSMechBayPanel");
            GameObject udsMechBayRGW = UnityEngine.Object.Instantiate(hbsMechBayGroupWidget.transform.gameObject);
            udsMechBayRGW.transform.localPosition = new Vector3(
                udsMechBayRGW.transform.localPosition.x,
                udsMechBayRGW.transform.localPosition.y + 150,
                0 // Do not initialize to panel_2.transform.localPosition.z, which is set by HBS to -4900. 
                );
            udsMechBayRGW.gameObject.name = ModConsts.UI_MECHBAY_PANEL_GO_NAME;
            udsMechBayRGW.transform.parent = hbsMechBayGroupWidget.transform.parent;
            udsMechBayRGW.transform.localPosition = hbsMechBayGroupWidget.transform.localPosition; // 50, -31, 0
            udsMechBayRGW.transform.localScale = hbsMechBayGroupWidget.transform.localScale; // 1, 1, 1
            RectTransform udsMechBayRGW_RT = udsMechBayRGW.GetComponent<RectTransform>();

            // Build a scroll, viewport, and content heirarchy to enable a scrollbar
            GameObject layoutBaysGO = udsMechBayRGW.FindFirstChildNamed("layout_bays");

            Mod.Log.Trace?.Log($"Building UDSMechBayPanel scroll panel");
            GameObject hangarBaysScrollGO = new(ModConsts.UI_MECHBAY_SCROLLBAR_PANEL_GO_NAME);
            hangarBaysScrollGO.transform.parent = layoutBaysGO.transform.parent;
            hangarBaysScrollGO.AddComponent<RectTransform>();
            hangarBaysScrollGO.AddComponent<CanvasRenderer>();
            hangarBaysScrollGO.AddComponent<NestedPrefabAnchor>();
            hangarBaysScrollGO.tag = "NestedPrefabParent";
            //Image scrollImageComp = hangarBaysScrollGO.AddComponent<Image>(); // TODO: REMOVE - TESTING ONLY
            //scrollImageComp.color = Color.red;
            RectTransform scrollRT = hangarBaysScrollGO.GetComponent<RectTransform>();
            scrollRT.sizeDelta = udsMechBayRGW_RT.sizeDelta;
            scrollRT.localPosition = Vector3.zero;

            Mod.Log.Trace?.Log($"Building UDSMechBayPanel scroll viewport");
            GameObject hangarBaysViewportGO = new(ModConsts.UI_MECHBAY_SCROLLBAR_VIEWPORT_GO_NAME);
            hangarBaysViewportGO.transform.parent = hangarBaysScrollGO.transform;
            hangarBaysViewportGO.AddComponent<RectTransform>();
            hangarBaysViewportGO.AddComponent<CanvasRenderer>();
            hangarBaysViewportGO.AddComponent<RectTransform>();
            //Image viewportImageComp = hangarBaysViewportGO.AddComponent<Image>(); // TODO: REMOVE - TESTING ONLY
            //viewportImageComp.color = Color.yellow;
            RectTransform viewportRT = hangarBaysViewportGO.GetComponent<RectTransform>();
            viewportRT.sizeDelta = udsMechBayRGW_RT.sizeDelta;
            viewportRT.localPosition = Vector3.zero;

            // Move layout-bays under the new viewport 
            layoutBaysGO.name = ModConsts.UI_MECHBAY_SCROLLBAR_CONTENT_GO_NAME;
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

            Mod.Log.Debug?.Log($"Prefab '{ScrollBarPrefab}' exists in cache? : {dataManager.IsPrefabInPool(ScrollBarPrefab)}");
            GameObject scrollBarPrefabGO = dataManager.PooledInstantiate(
                ScrollBarPrefab,
                BattleTechResourceType.UIModulePrefabs,
                hangarBaysScrollGO.transform.position,
                hangarBaysScrollGO.transform.rotation,
                hangarBaysScrollGO.transform
                );
            Scrollbar scrollbarComp = scrollBarPrefabGO?.GetComponent<Scrollbar>();
            scrollbarComp.value = 1; // Forces the scrollbar to the top value, so we start at the top
            RectTransform scrollbarRT = scrollBarPrefabGO.GetComponent<RectTransform>();
            scrollbarRT.sizeDelta = new(6, 1);
            scrollbarRT.localPosition = new(402, 0, 0);

            baysScrollRectScrolLRect.verticalScrollbar = scrollbarComp;

            return udsMechBayRGW.GetComponent<MechBayRowGroupWidget>();
        }
    }
}
