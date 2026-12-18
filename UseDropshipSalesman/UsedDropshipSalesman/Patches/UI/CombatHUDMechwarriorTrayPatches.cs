using BattleTech.Data;
using BattleTech.UI;
using BestHTTP.SignalR.Hubs;
using CustomUnits;
using HBS.Extensions;
using SVGImporter;
using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UsedDropshipSalesman.Helper;
using static Utilities;

namespace UsedDropshipSalesman.Patches.UI
{

    [HarmonyPatch(typeof(CombatHUDMechwarriorTray), "Init")]
    static class CombatHUDMechwarriorTray_Init
    {

        static void Postfix(CombatHUDMechwarriorTray __instance, CombatGameState Combat, CombatHUD HUD)
        {
            if (__instance == null || Combat == null || HUD == null) return;

            Mod.Log.Trace?.Log("==== CombatHUDMechwarriorTray_Init - entered.");

            if (__instance.Combat.ActiveContract.ContractTypeValue.IsSkirmish) return; // Nothing to do
        }
    }

    [HarmonyPatch(typeof(CombatHUDMechwarriorTray), "InitAbilityButtons")]
    static class CombatHUDMechwarriorTray_InitAbilityButtons
    {
        static bool IsInitialized = false;

        static void Postfix(CombatHUDMechwarriorTray __instance, AbstractActor actor)
        {
            if (__instance == null) return; // nothing to do
            if (__instance.Combat.ActiveContract.ContractTypeValue.IsSkirmish) return; // Nothing to do

            if (IsInitialized) return;

        }
    }
}
