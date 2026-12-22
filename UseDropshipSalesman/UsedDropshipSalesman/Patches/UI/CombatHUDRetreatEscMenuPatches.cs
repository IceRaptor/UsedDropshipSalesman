using BattleTech.UI;
using BestHTTP.SignalR.Hubs;
using HBS.Extensions;
using SVGImporter;
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace UsedDropshipSalesman.Patches.UI
{

    [HarmonyPatch(typeof(CombatHUDRetreatEscMenu), "Init")]
    static class CombatHUDRetreatEscMenu_Init
    {
        static void Postfix(CombatHUDRetreatEscMenu __instance, CombatGameState Combat, CombatHUD HUD)
        {
            if (__instance == null || Combat == null || HUD == null) return;

            Mod.Log.Trace?.Log("==== CombatHUDRetreatEscMenu_Init - entered.");

            if (__instance.Combat == null || __instance.Combat.ActiveContract == null) return; // nothing to do
            if (__instance.Combat.ActiveContract.ContractTypeValue.IsSkirmish) return; // Nothing to do

            
        }
    }

    [HarmonyPatch(typeof(CombatHUDRetreatEscMenu), "Update")]
    static class CombatHUDRetreatEscMenu_Update
    {
        //static GameObject newLayoutGroupGO = null;

        static void Postfix(CombatHUDRetreatEscMenu __instance)
        {
            if (__instance == null || __instance.isArena) return; // nothing to do
        }
    }
}
