using BattleTech.Data;
using BattleTech.Save;
using BattleTech.Save.SaveGameStructure;
using BattleTech.UI;
using CustAmmoCategories;
using CustomUnits;
using CustomUnits.CustomHangars;
using HBS.Collections;
using HBS.Extensions;
using Localize;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UsedDropshipSalesman.Defs;
using UsedDropshipSalesman.Helper;

namespace UsedDropshipSalesman.Patches
{
    [HarmonyPatch(typeof(SimGameState), "InitCompanyStats")]
    static class SimGameState_InitCompanyStats
    {
        static void Postfix(SimGameState __instance)
        {
            Mod.Log.Trace?.Log("==== SimGameState_InitCompanyStats::Postfix - entered.");
            __instance.companyStats.AddStatistic<String>(ModConsts.STAT_CURRENT_DROPSHIP, Mod.Config.FallbackDropship);

            Mod.Log.Debug?.Log($"Adding button stats");
            __instance.companyStats.AddStatistic<String>(ModConsts.STAT_COMBAT_BTN_1_ABILITYDEF_ID, String.Empty);
            __instance.companyStats.AddStatistic<String>(ModConsts.STAT_COMBAT_BTN_2_ABILITYDEF_ID, String.Empty);
            __instance.companyStats.AddStatistic<String>(ModConsts.STAT_COMBAT_BTN_3_ABILITYDEF_ID, String.Empty);
            __instance.companyStats.AddStatistic<String>(ModConsts.STAT_COMBAT_BTN_4_ABILITYDEF_ID, String.Empty);

            Mod.Log.Debug?.Log($"Adding additional stats");
            __instance.companyStats.AddStatistic<int>(ModConsts.STAT_ADDITIONAL_DROP_TONNAGE, 0);
            __instance.companyStats.AddStatistic<int>(ModConsts.STAT_ADDITIONAL_BERTHS, 0);

            //Mod.Log.Debug?.Log($"Iterating customHangers");
            //foreach (string hangarId in UpgradeHelper.AllCustomHangarIds())
            //{
            //    String hangarLabel = CustomHangarHelper.GetHangarLabel(hangarId);
            //    String customStat = $"{ModConsts.STAT_ADDITIONAL_HANGARS_PREFIX}{hangarLabel}";
            //    Mod.Log.Debug?.Log($"Adding statistic for customHangar: {hangarLabel} as: {customStat}");
            //    __instance.companyStats.AddStatistic<int>(customStat, 0);
            //}

            Mod.Log.Debug?.Log("Iterating hangarRow.capacity stats");
            foreach (String statName in Mod.Config.AllHangarCapacityStats)
            {
                Mod.Log.Debug?.Log($"  -- added: {statName}");
                __instance.companyStats.AddStatistic<int>(statName, 0);
            }

            // Force there to be 3 full mechbays for all ships, and let CU constraints handle the rest
            __instance.companyStats.Set<int>(__instance.Constants.Story.MechBayPodsID, 3);
        }
    }

    [HarmonyPatch(typeof(SimGameState), "Rehydrate")]
    static class SimGameState_Rehydrate
    {

        static void Prefix(GameInstanceSave gameInstanceSave, SimGameState __instance)
        {
            Mod.Log.Trace?.Log("==== SimGameState_Rehydrate::Prefix - entered.");
        }

        static void Postfix(GameInstanceSave gameInstanceSave, SimGameState __instance)
        {
            Mod.Log.Trace?.Log("==== SimGameState_Rehydrate::Postfix - entered.");

            if (!__instance.CompanyStats.ContainsStatistic(ModConsts.STAT_CURRENT_DROPSHIP))
            {
                Mod.Log.Debug?.Log($"Game without UDS stats loaded, initializing to default dropship: {Mod.Config.FallbackDropship}");
                __instance.CompanyStats.AddStatistic<string>(ModConsts.STAT_CURRENT_DROPSHIP, Mod.Config.FallbackDropship);
                __instance.CompanyStats.Set<string>(ModConsts.STAT_CURRENT_DROPSHIP, Mod.Config.FallbackDropship);

                Mod.Log.Debug?.Log($"Adding button stats");
                __instance.companyStats.AddStatistic<String>(ModConsts.STAT_COMBAT_BTN_1_ABILITYDEF_ID, String.Empty);
                __instance.companyStats.AddStatistic<String>(ModConsts.STAT_COMBAT_BTN_2_ABILITYDEF_ID, String.Empty);
                __instance.companyStats.AddStatistic<String>(ModConsts.STAT_COMBAT_BTN_3_ABILITYDEF_ID, String.Empty);
                __instance.companyStats.AddStatistic<String>(ModConsts.STAT_COMBAT_BTN_4_ABILITYDEF_ID, String.Empty);

                Mod.Log.Debug?.Log($"Adding additional stats");
                __instance.companyStats.AddStatistic<int>(ModConsts.STAT_ADDITIONAL_DROP_TONNAGE, 0);
                __instance.companyStats.AddStatistic<int>(ModConsts.STAT_ADDITIONAL_BERTHS, 0);

                //Mod.Log.Debug?.Log($"Iterating customHangers");
                //foreach (string hangarId in UpgradeHelper.AllCustomHangarIds())
                //{
                //    String hangarLabel = CustomHangarHelper.GetHangarLabel(hangarId);
                //    String customStat = $"{ModConsts.STAT_ADDITIONAL_HANGARS_PREFIX}{hangarLabel}";
                //    Mod.Log.Debug?.Log($"Adding statistic for customHangar: {hangarLabel} as: {customStat}");
                //    __instance.companyStats.AddStatistic<int>(customStat, 0);
                //}

                Mod.Log.Debug?.Log("Iterating hangarRow.capacity stats");
                foreach (String statName in Mod.Config.AllHangarCapacityStats)
                {
                    if (!__instance.CompanyStats.ContainsStatistic(statName))
                    {
                        Mod.Log.Debug?.Log($"  -- added: {statName}");
                        __instance.companyStats.AddStatistic<int>(statName, 0);
                    }
                }

                // Save the dropship state
                Mod.ModSaveData.CurrentDropshipId = Mod.Config.FallbackDropship;

                Mod.Log.Debug?.Log($"Current dropship value is: {__instance.CompanyStats.GetValue<string>(ModConsts.STAT_CURRENT_DROPSHIP)}");
            }
            else
            {
                Mod.Log.Debug?.Log($"Current dropship is: {__instance.CompanyStats.GetValue<String>(ModConsts.STAT_CURRENT_DROPSHIP)}");
                Mod.Log.Debug?.Log($"SaveState is: {Mod.ModSaveData}");
            }

            // FIX CORRUPTED customHangers that were set as strings instead of ints
            Mod.Log.Debug?.Log($"UPSERTING customHanger defs");
            foreach (string hangarId in UpgradeHelper.AllCustomHangarIds())
            {
                String customStatName = $"{ModConsts.STAT_ADDITIONAL_HANGARS_PREFIX}{hangarId}";
                if (__instance.CompanyStats.ContainsStatistic(customStatName))
                {
                    Statistic customHangarStat = __instance.CompanyStats.GetStatistic(customStatName);
                    Mod.Log.Info?.Log($"CustomHangar stat: '{customStatName}' detected with value type: {customHangarStat.ValueType()}");
                    if (customHangarStat.ValueType() == typeof(String))
                    {
                        Mod.Log.Info?.Log($" BORKED=> stat: {customHangarStat.name} has currentValue: '{customHangarStat.value}' and valueType: {customHangarStat.ValueType()}");

                        Int32.TryParse(customHangarStat.Value<String>(), out int currentVal);
                        __instance.CompanyStats.RemoveStatistic(customStatName);

                        // Re-add the stat
                        __instance.companyStats.AddStatistic<int>(customStatName, 0);
                        Statistic newStat = __instance.CompanyStats.GetStatistic(customStatName);
                        newStat.SetValue<int>(currentVal);
                        Mod.Log.Info?.Log($" FIXED=> stat: {newStat.name} has currentValue: '{newStat.value}' and valueType: {newStat.ValueType()}");

                        // TODO: Iterate shipUpgradeDefs to fix missing capacity
                        foreach (ShipModuleUpgrade shipModuleUpgrade in __instance.ShipUpgrades)
                        {
                            if (shipModuleUpgrade.Stats != null && shipModuleUpgrade.Stats.Length > 0)
                            {
                                foreach (SimGameStat simGameStat in shipModuleUpgrade.Stats)
                                {
                                    if (!String.IsNullOrEmpty(simGameStat.name) && String.Equals(simGameStat.name, customStatName))
                                    {
                                        Mod.Log.Info?.Log($" ShipModuleUpgrade: {shipModuleUpgrade?.Description?.Id} has stat: {customStatName}, applying modifier");
                                        newStat.SetValue<int>(newStat.Value<int>() + simGameStat.ToInt());
                                    }
                                }
                            }
                        }
                    }
                }
                else
                {
                    Mod.Log.Info?.Log($"CustomHangar stat: '{customStatName}' missing, adding it.");
                    // Stat is missing, add it
                    __instance.companyStats.AddStatistic<int>(customStatName, 0);

                    // TODO: Iterate shipUpgradeDefs to fix missing capacity
                    Statistic newStat = __instance.CompanyStats.GetStatistic(customStatName);
                    foreach (ShipModuleUpgrade shipModuleUpgrade in __instance.ShipUpgrades)
                    {
                        if (shipModuleUpgrade.Stats != null && shipModuleUpgrade.Stats.Length > 0)
                        {
                            foreach (SimGameStat simGameStat in shipModuleUpgrade.Stats)
                            {
                                if (!String.IsNullOrEmpty(simGameStat.name) && String.Equals(simGameStat.name, customStatName))
                                {
                                    Mod.Log.Info?.Log($" ShipModuleUpgrade: {shipModuleUpgrade?.Description?.Id} has stat: {customStatName}, applying modifier");
                                    newStat.SetValue<int>(newStat.Value<int>() + simGameStat.ToInt());
                                }
                            }
                        }
                    }

                }
            }

            // Force there to be 3 full mechbays for all ships, and let CU constraints handle the rest
            __instance.companyStats.Set<int>(__instance.Constants.Story.MechBayPodsID, 3);

            // Finally, update all the hangars again. This will also fire on InitFromSave (for new careers) but needs to be here for existing ones
            Mod.Config.Dropships.TryGetValue(Mod.ModSaveData.CurrentDropshipId, out DropshipConfig newConfig);
            UpgradeHelper.UpdateDropConfig(newConfig);
            UpgradeHelper.UpdateHangarConfig(newConfig, __instance);
        }
    }

    [HarmonyPatch(typeof(SimGameState), "OnDayPassed")]
    static class SimGameState_OnDayPassed
    {
        static void Postfix(int timeLapse, SimGameState __instance)
        {
            Mod.Log.Trace?.Log("==== SimGameState_OnDayPassed - entered.");

            if (__instance == null) return;

            if (ModState.CustomAnimator != null)
            {
                bool inOrbit = __instance.TravelState == SimGameTravelStatus.IN_SYSTEM;
                Mod.Log.Trace?.Log($"Setting customAnimator params inOrbit: {ModConsts.MOD_ANIMATOR_PARAM_IN_ORBIT}");
                ModState.CustomAnimator.SetBool(ModConsts.MOD_ANIMATOR_PARAM_IN_ORBIT, inOrbit);
            }

            // Check for a difference in ships
            string currDropshipId = __instance.CompanyStats.GetValue<String>(ModConsts.STAT_CURRENT_DROPSHIP);
            Mod.Log.Debug?.Log($"Current dropship stat is: {currDropshipId}, SaveState is: {Mod.ModSaveData}");
            if (!String.Equals(currDropshipId, Mod.ModSaveData.CurrentDropshipId, StringComparison.InvariantCultureIgnoreCase))
            {
                Mod.Log.Info?.Log($"Current dropship stat: {currDropshipId} does not match SaveState: {Mod.ModSaveData.CurrentDropshipId}, changing dropship.");

                // TODO: Add dialog when traveling 
                if (__instance.TravelState != SimGameTravelStatus.IN_SYSTEM) { return; } // Only process dropship upgrades at a planet

                Mod.Config.Dropships.TryGetValue(Mod.ModSaveData.CurrentDropshipId, out DropshipConfig oldConfig);
                Mod.Config.Dropships.TryGetValue(currDropshipId, out DropshipConfig newConfig);
                bool upgradeIsBlocked = UpgradeHelper.IsUpgradeBlocked(newConfig, oldConfig, __instance);
                if (upgradeIsBlocked) {
                    __instance.RoomManager.ShipRoom.TimePlayPause.ToggleTime();
                    return; 
                } // Dialog will fire and try again tomorrow

                // Stop the engines before making any changes 
                __instance.SpaceController.argo.engine.StopEngine(true);
                __instance.SpaceController.argo.isLoading = true;

                Mod.Log.Info?.Log($"Reverting dropship: {oldConfig.CustomDropship.Description.Id}");
                UpgradeHelper.RevertUpgrades(oldConfig, SimGameState_Debug.sim);

                Mod.Log.Info?.Log($"Applying upgrades for new dropship: {newConfig.CustomDropship.Description.Id}");
                UpgradeHelper.ApplyUpgrades(newConfig, SimGameState_Debug.sim);
                EngineeringScreenUIHelper.RefreshUpgradeIcons(__instance.RoomManager.EngineeringRoom.engineeringScreen, newConfig);

                UpgradeHelper.UpdateDropConfig(newConfig);
                UpgradeHelper.UpdateHangarConfig(newConfig, __instance);
                UIHelper.UpdateHangerConfig(newConfig, __instance);

                Mod.ModSaveData.CurrentDropshipId = currDropshipId;

                // This should update the visuals. Make sure to disable the engine first to prevent the travel bug
                __instance.SpaceController.SetShip(DropshipType.Argo);

                // Pause after the upgrade
                __instance.RoomManager.ShipRoom.TimePlayPause.ToggleTime();
                __instance.SpaceController.argo.isLoading = false;
            }
            else
            {
                Mod.Log.Trace?.Log($"Current dropship stat: {currDropshipId} matches saved dropship: {Mod.ModSaveData.CurrentDropshipId}, skipping.");
            }
        }
    }

    [HarmonyPatch(typeof(SimGameState), "SetSimShip")]
    static class SimGameState_SetSimShip
    {
        static void Postfix(DropshipType dropship, SimGameState __instance)
        {
            Mod.Log.Trace?.Log("==== SimGameState_SetSimShip - entered.");
        }
    }

    [HarmonyPatch(typeof(SimGameState), "CompleteArgoUpgrade")]
    static class SimGameState_CompleteArgoUpgrade
    {
        static void Postfix(SimGameState __instance, WorkOrderEntry_ArgoUpgradeGeneric order)
        {
            Mod.Log.Trace?.Log("==== SimGameState_CompleteArgoUpgrade - entered.");
            if (__instance == null || __instance?.RoomManager?.EngineeringRoom?.engineeringScreen == null) return; // Nothing to do

            // Refresh argo upgrade colors
            var currentDropshipId = Mod.ModSaveData.CurrentDropshipId;
            Mod.Config.Dropships.TryGetValue(currentDropshipId, out DropshipConfig config);
            if (config == null)
            {
                Mod.Log.Error?.Log($"Cannot find dropship with id: {currentDropshipId} - this should not happen!");
                return;
            }
            EngineeringScreenUIHelper.  RefreshUpgradeIcons(__instance.RoomManager.EngineeringRoom.engineeringScreen, config);

            // Sync constraints
            bool refreshConstraints = false;
            ShipModuleUpgrade upgrade = __instance.DataManager.ShipUpgradeDefs.Get(order.upgradeID);
            if (upgrade != null && upgrade.Stats != null && upgrade.Stats.Length > 0)
            {
                foreach (SimGameStat stat in upgrade.Stats)
                {
                    if (!String.IsNullOrEmpty(stat.name) && stat.name.StartsWith(ModConsts.STAT_ADDITIONAL_HANGARS_PREFIX))
                    {
                        Mod.Log.Info?.Log($"Hangar upgrade stat: {stat.name} found, refreshing constraints.");
                        refreshConstraints = true;
                    }
                }
            }

            if (refreshConstraints)
            {
                UpgradeHelper.UpdateHangarConfig(config, __instance);
            }
            
        }
    }

    [HarmonyPatch(typeof(SimGameState), "AddArgoUpgrade")]
    static class SimGameState_AddArgoUpgrade
    {
        static void Prefix(bool __runOriginal, ShipModuleUpgrade upgrade, SimGameState __instance, out DropshipType __state)
        {
            Mod.Log.Trace?.Log("==== SimGameState_AddArgoUpgrade-PREFIX- entered");
            // Skip processing if spacecontroller isn't valid; prevents event generated argoUpgrade error
            if (__instance == null || __instance.SpaceController == null) {
                __state = DropshipType.Argo;
                return; 
            }

            // Force the type so all upgrade logic applies
            __state = __instance.CurDropship;
            __instance.CurDropship = DropshipType.Argo;
            Mod.Log.Trace?.Log($"state: {__state} sgs.currentDropship: {__instance.CurDropship}");

        }

        static void Postfix(ShipModuleUpgrade upgrade, SimGameState __instance, DropshipType __state)
        {
            Mod.Log.Trace?.Log("==== SimGameState_AddArgoUpgrade-POSTFIX - entered");
            // Skip processing if spacecontroller isn't valid; prevents event generated argoUpgrade error
            if (__instance == null || __instance.SpaceController == null) { return; }

            __instance.CurDropship = __state;
            Mod.Log.Trace?.Log($"state: {__state} sgs.currentDropship: {__instance.CurDropship}");
        }
    }

    [HarmonyPatch(typeof(SimGameState), "QueueArgoUpgrade")]
    static class SimGameState_QueueArgoUpgrade
    {
        static void Postfix(ShipModuleUpgrade requestedUpgrade, SimGameState __instance)
        {
            Mod.Log.Trace?.Log("==== SimGameState_QueueArgoUpgrade - entered");
        }
    }

    [HarmonyPatch(typeof(SimGameState), "UpdateArgoUpgrades")]
    static class SimGameState_UpdateArgoUpgrades
    {
        static void Postfix(bool passDay, SimGameState __instance)
        {
            Mod.Log.Trace?.Log("==== SimGameState_UpdateArgoUpgrades - entered");
        }
    }

    // Invoked on F7
    [HarmonyPatch(typeof(SimGameState_Debug), "SimDebug_ToggleCurrentShipType")]
    static class SimGameState_Debug_SimDebug_ToggleCurrentShipType
    {
        static void Prefix(ref bool __runOriginal)
        {
            if (!__runOriginal) return;

            Mod.Log.Trace?.Log("==== SimGameState_Debug_SimDebug_ToggleCurrentShipType - entered");

            if (!__runOriginal) return;

            if (!SimGameState_Debug.isSimAvailable) return;

            __runOriginal = false;


            StringBuilder bodyText = new("Choose a dropship from the options below:<br><br><align=left>");
            foreach (KeyValuePair<string, DropshipConfig> kvp in Mod.Config.Dropships)
            {
                bodyText.Append($"  <b>'{kvp.Value.CustomDropship.Description.Id}'</b> name: '{kvp.Value.CustomDropship.Description.Name}'<br>");
            }
            bodyText.Append("<br><align=center>Enter the EXACT dropship_id below, then pass one game day.");
            var gpb = GenericPopupBuilder.Create("DEBUG: Choose Dropship", bodyText.ToString())
                .CancelOnEscape()
                .AddInput("DropshipID", delegate (string dropshipId) { SetCurrentDropship(dropshipId); }, "", false, false)
                .Render();
        }
        private static void SetCurrentDropship(string dropshipId)
        {
            if (!SimGameState_Debug.isSimAvailable) return;

            SimGameState_Debug.sim.CompanyStats.Set(ModConsts.STAT_CURRENT_DROPSHIP, dropshipId);
        }
    }

    // Invoked at the end of character creation
    [HarmonyPatch(typeof(SimGameState), "InitStartingPlanet_TEMP")]
    static class SimGameState_InitStartingPlanet_TEMP
    {
        static void Postfix(SimGameState __instance)
        {
            Mod.Log.Trace?.Log("==== SimGameState_InitStartingPlanet_TEMP - entered");

            // CurrSystem should be set to the start position of the selected life path
            Mod.Log.Debug?.Log($"Starting system is: {__instance.CurSystem?.Name}");

            var found = Mod.Config.CareerStartDropshipByPlanetName.TryGetValue(__instance.CurSystem.Name, out string startingDropshipId);
            if (!found)
            {
                startingDropshipId = Mod.Config.FallbackDropship;
            }

            __instance.CompanyStats.Set<String>(ModConsts.STAT_CURRENT_DROPSHIP, startingDropshipId);
            Mod.ModSaveData.Reset();
            Mod.ModSaveData.CurrentDropshipId = startingDropshipId;

            // Setup values at career start
            Mod.Config.Dropships.TryGetValue(startingDropshipId, out DropshipConfig newConfig);
            UpgradeHelper.ApplyUpgrades(newConfig, SimGameState_Debug.sim);
            UpgradeHelper.UpdateDropConfig(newConfig);
            UpgradeHelper.UpdateHangarConfig(newConfig, __instance);

            Mod.Log.Debug?.Log($"Current dropship is: {__instance.CompanyStats.GetValue<String>(ModConsts.STAT_CURRENT_DROPSHIP)}");
            Mod.Log.Debug?.Log($"SaveState is: {Mod.ModSaveData}");
        }
    }

    // Invoked at the end of character creation
    [HarmonyPatch(typeof(SimGameState), "InitFromSave")]
    static class SimGameState_InitFromSave
    {
        static void Postfix(SimGameState __instance)
        {
            Mod.Log.Trace?.Log("==== SimGameState_InitFromSave::Postfix - entered");

            // Update CAC settings on save load
            Mod.Config.Dropships.TryGetValue(Mod.ModSaveData.CurrentDropshipId, out DropshipConfig newConfig);
            UpgradeHelper.UpdateDropConfig(newConfig);
            UpgradeHelper.UpdateHangarConfig(newConfig, __instance);
        }
    }

    // Limits the count of mechwarriors available
    [HarmonyPatch(typeof(SimGameState), "GetMaxMechWarriors")]
    static class SimGameState_GetMaxMechWarriors
    {
        static void Postfix(SimGameState __instance, ref int __result)
        {
            Mod.Log.Trace?.Log("==== SimGameState_GetMaxMechWarriors - entered");

            if (__instance == null) { return; }
            if (Mod.ModSaveData == null) { return; } // This can be invoked before the save is hydrated, so short-circuit

            Mod.Log.Trace?.Log($"Resolving MaxMechwarriors for dropshipId: {Mod.ModSaveData?.CurrentDropshipId}");
            var hasValue = Mod.Config.Dropships.TryGetValue(Mod.ModSaveData.CurrentDropshipId, out DropshipConfig dropshipConfig);
            if (!hasValue) 
            {
                Mod.Log.Warning?.Log($"Failed to lookup dropship config for: {Mod.ModSaveData.CurrentDropshipId}, this should not happen! TELL FROST");
                return;
            }

            int additionalBerths = __instance.companyStats.GetValue<int>(ModConsts.STAT_ADDITIONAL_BERTHS);
            int currentBerthMax = dropshipConfig.CustomDropship.Berths.BasePilots + additionalBerths;
            if (currentBerthMax > dropshipConfig.CustomDropship.Berths.MaxPilots)
            {
                currentBerthMax = dropshipConfig.CustomDropship.Berths.MaxPilots;
            }

            Mod.Log.Debug?.Log($"CurrentBerthMax = {currentBerthMax}  baseBerths: {dropshipConfig.CustomDropship.Berths.BasePilots} + additionalBerths: {additionalBerths}");
            __result = currentBerthMax;
        }
    }

    // Total maintenance cost for the ship
    [HarmonyPatch(typeof(SimGameState), "GetShipBaseMaintenanceCost")]
    static class SimGameState_GetShipBaseMaintenanceCost
    {
        static void Postfix(SimGameState __instance, ref int __result)
        {
            Mod.Log.Trace?.Log("==== SimGameState_GetShipBaseMaintenanceCost - entered");

            if (__instance == null) { return; }
            if (Mod.ModSaveData == null) { return; } // This can be invoked before the save is hydrated, so short-circuit

            var hasValue = Mod.Config.Dropships.TryGetValue(Mod.ModSaveData.CurrentDropshipId, out DropshipConfig dropshipConfig);
            if (!hasValue)
            {
                Mod.Log.Warning?.Log($"Failed to lookup dropship config for: {Mod.ModSaveData.CurrentDropshipId}, this should not happen! TELL FROST");
                return;
            }

            Mod.Log.Debug?.Log($"Returning {dropshipConfig.CustomDropship.Costs.Upkeep} for monthly dropship cost.");
            __result = dropshipConfig.CustomDropship.Costs.Upkeep;
        }
    }

    [HarmonyPatch(typeof(SimGameState), "StartContract")]
    static class SimGameState_StartContract
    {
        static void Postfix(SimGameState __instance, Contract contract)
        {
            Mod.Log.Trace?.Log("==== SimGameState_StartContract - entered.");

            // Sync the combat button state between the simgame and combat boundaries
            ModState.CombatButton_1_AbilityDefId = __instance.companyStats.GetValue<String>(ModConsts.STAT_COMBAT_BTN_1_ABILITYDEF_ID);
            ModState.CombatButton_2_AbilityDefId = __instance.companyStats.GetValue<String>(ModConsts.STAT_COMBAT_BTN_2_ABILITYDEF_ID);
            ModState.CombatButton_3_AbilityDefId = __instance.companyStats.GetValue<String>(ModConsts.STAT_COMBAT_BTN_3_ABILITYDEF_ID);
            ModState.CombatButton_4_AbilityDefId = __instance.companyStats.GetValue<String>(ModConsts.STAT_COMBAT_BTN_4_ABILITYDEF_ID);
            Mod.Log.Info?.Log($"Synced CombatButton AbilitryDefs:" +
                $"combatButton1: {ModState.CombatButton_1_AbilityDefId}  combatButton2: {ModState.CombatButton_2_AbilityDefId}  " +
                $"combatButton3: {ModState.CombatButton_3_AbilityDefId}  combatButton4: {ModState.CombatButton_4_AbilityDefId}  ");
        }
    }

    [HarmonyPatch(typeof(SimGameState), "BuildSimGameStatsResults")]
    static class SimGameState_BuildSimGameStatsResults
    {
        static void Postfix(SimGameState __instance, ref List<ResultDescriptionEntry> __result)
        {
            Mod.Log.Trace?.Log("==== SimGameState_BuildSimGameStatsResults:Postfix - entered.");

            // Scan for any stat descs that could not be interpolated
            List<ResultDescriptionEntry> newEntries = new();
            Mod.Log.Debug?.Log("Iterating ResultDescriptionEntry objects:");
            foreach (ResultDescriptionEntry rde in __result)
            {
                Mod.Log.Debug?.Log($" -- StatName: '{rde.statName}'  Text: '{rde.Text}'");
                // Check for missing strings
                String rdeText = rde.Text.SafeToString();
                if (rdeText.Contains("[[DM.SimGameStatDescDefs[MissingStatDescDef], ERROR:") && rde.statName.StartsWith("UDS_", StringComparison.InvariantCultureIgnoreCase))
                {
                    // Lookup the button description 
                    string statText = Mod.LocalizedText.UpgradeDescs_Stats.ContainsKey(rde.statName)
                        ? Mod.LocalizedText.UpgradeDescs_Stats[rde.statName] : rde.statName;

                    string newText = "ERROR / UNKNOWN";
                    // Look for an abilityDef
                    if (rdeText.Contains("AbilityDefCMD_UDS"))
                    {
                        string abilityDefId = rdeText.Substring(rdeText.IndexOf("AbilityDefCMD_UDS")).Trim();
                        Mod.Log.Debug?.Log($"Resolving abilityDef: '{abilityDefId}'");
                        newText = Mod.LocalizedText.UpgradeDescs_Abilities.ContainsKey(abilityDefId) ? Mod.LocalizedText.UpgradeDescs_Abilities[abilityDefId] : "UNKNOWN ABILITY DEF";
                    }

                    newEntries.Add(new ResultDescriptionEntry(newText, rde.Context, null));
                }
                else
                {
                    newEntries.Add(rde);
                }
            }

            //  -- StatName: 'UDS_COMBAT_BTN_1_ABILITYDEF_ID'  Text: '• [[DM.SimGameStatDescDefs[MissingStatDescDef], ERROR: SimGameStat UDS_COMBAT_BTN_1_ABILITYDEF_ID]] AbilityDefCMD_UDS_Strafe_Light
             
            __result.Clear();
            __result.AddRange(newEntries);
            Mod.Log.Info?.Log($"Synced CombatButton AbilitryDefs:" +
                $"combatButton1: {ModState.CombatButton_1_AbilityDefId}  combatButton2: {ModState.CombatButton_2_AbilityDefId}  " +
                $"combatButton3: {ModState.CombatButton_3_AbilityDefId}  combatButton4: {ModState.CombatButton_4_AbilityDefId}  ");
        }
    }

}
