using BattleTech.Save.SaveGameStructure;
using CustomAmmoCategoriesLog;
using CustomUnits.CustomHangars;
using HBS.Logging;
using JwTweaks.Data;
using JwTweaks.Features;
using ModTek.Public;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using UsedDropshipSalesman.Data;
using UsedDropshipSalesman.Defs;
using static CustomUnits.CustomHangars.CustomHangarHelper;

namespace UsedDropshipSalesman
{

    public static class Mod
    {
        public const string HarmonyPackage = "us.frostraptor.UsedDropshipSalesman";
        public static UDSSaveData ModSaveData = new();


        internal static NullableLogger Log = NullableLogger.GetLogger("UsedDropshipSalesman", NullableLogger.TraceLogLevel);
        internal static ModConfig Config;
        internal static ModText LocalizedText;

        //public static readonly Random Random = new Random();

        public static void Init(string modDirectory, string settingsJSON)
        {
            try
            {
                string settingsFile = Path.Combine(modDirectory, "settings.json");
                using StreamReader reader = new(settingsFile);
                string settingsText = reader.ReadToEnd();
                Mod.Config = JsonConvert.DeserializeObject<ModConfig>(settingsText);
            }
            catch (Exception e)
            {
                Mod.Config = new ModConfig();
                Log.Warning?.Log($"Failed to read settings file!", e);
            }

            Log.Debug?.Log($"ModDir is:{modDirectory}");
            Log.Debug?.Log($"mod.json settings are:({settingsJSON})");

            Assembly asm = Assembly.GetExecutingAssembly();
            FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(asm.Location);
            Log.Info?.Log($"AssemblyVersion: {fvi.FileVersion}");

            // Initialize the mod settings
            Mod.Config.Init();

            // Read localization
            string localizationPath = Path.Combine(modDirectory, "./localized_text.json");
            try
            {
                string jsonS = File.ReadAllText(localizationPath);
                Mod.LocalizedText = JsonConvert.DeserializeObject<ModText>(jsonS);
                Mod.Log.Info?.Log("Successfully read mod localization files.");
            }
            catch (Exception e)
            {
                Mod.LocalizedText = new ModText();
                Mod.Log.Error?.Log($"Failed to read localizations from: {localizationPath} due to error!", e);
            }
            Mod.LocalizedText.InitUnset();
            Mod.LocalizedText.LogConfig();

            // Initialize the custom save block
            JsonSaveBlock<UDSSaveData> udsSaveDataBlock = new()
            {
                Data = Mod.ModSaveData
            };
            SaveSerializationManager.RegisterCustomSaveBlock(udsSaveDataBlock, "UDSSaveDataBlock");

            // Initialize modules
            Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), HarmonyPackage);

        }

        public static void FinishedLoading(Dictionary<string, Dictionary<string, VersionManifestEntry>> customResources)
        {
            Mod.Log.Trace?.Log("==== ModInit::FinishedLoading invoked.");

            // Setup the dropship size constraints in CU
            Dictionary<string, CustomHangarConstraint> constraints = new Dictionary<string, CustomHangarConstraint>();
            constraints[CustomHangarHelper.BASE_HANGAR_ID] = new CustomHangarConstraint() { MaxAvailableUnits = 8 };
            constraints["vehicle_bays"] = new CustomHangarConstraint() { MaxAvailableUnits = 3 };
            constraints["battle_armor_bays"] = new CustomHangarConstraint() { MaxAvailableUnits = 14 };

            //CustomHangarHelper.SetConstraints(constraints, Mod.ModLabel);

            // Load the dropship and action configs
            if (customResources != null && customResources.Count > 0)
            {
                LoadUDSHangarRowDefs(customResources);
                LoadUDSDropshipDefs(customResources);
                LoadUDSCommandActionDefs(customResources);

                Mod.Log.Debug?.Log(" --- DONE ---");
            }

            // Make sure to log the config after everything loads and is defaulted
            Mod.Config.LogConfig();

        }

        private static void LoadUDSCommandActionDefs(Dictionary<string, Dictionary<string, VersionManifestEntry>> customResources)
        {
            Mod.Log.Debug?.Log(" --- LOADING UDS COMMAND ACTIONS ---");
            bool hasCommandActions = customResources.TryGetValue(ModConsts.CUSTOM_RESOURCE_COMMAND_ACTION_EFFECTS, out Dictionary<string, VersionManifestEntry> commandActionDefEntries);
            if (hasCommandActions)
            {
                foreach (KeyValuePair<string, VersionManifestEntry> kvp in commandActionDefEntries)
                {
                    Mod.Log.Debug?.Log($"Loading UDSCommandActionEffectsDef: {kvp.Key} from path: {kvp.Value.FilePath}");
                    try
                    {
                        string fileContent = File.ReadAllText(kvp.Value.FilePath);
                        Mod.Log.Trace?.Log($"Deserializing context to UDSCommandActionEffectsDef:\n'{fileContent}'");
                        UDSCommandActionEffectsDef commandActionDef = JsonConvert.DeserializeObject<UDSCommandActionEffectsDef>(fileContent);
                        foreach (JObject jObject in commandActionDef.EffectsData)
                        {
                            EffectData effectData = new();
                            effectData.FromJSON(jObject.ToString());
                            commandActionDef.Effects.Add(effectData);
                        }

                        bool isValid = commandActionDef.Validate();
                        if (isValid)
                        {
                            Mod.Log.Debug?.Log($"Adding UDSCommandActionEffectsDef with ID: {commandActionDef.Description.Id} to available commandActions.");
                            Mod.Config.CommandActionEffects.Add(commandActionDef.Description.Id, commandActionDef);

                        }
                        else
                        {
                            Mod.Log.Warning?.Log($"UDSCommandActionEffectsDef {commandActionDef?.Description?.Id} failed validation, skipping.!");
                        }
                    }
                    catch (Exception ex)
                    {
                        Mod.Log.Warning?.Log("Failed to read UDSCommandActionEffectsDef!", ex);
                    }
                }
            }
            else
            {
                Mod.Log.Warning?.Log("No UDSCommandActionEffectDefs provided, ensure no command actions require effects.");
            }
            Mod.Log.Debug?.Log(" --- DONE ---");
        }

        private static void LoadUDSDropshipDefs(Dictionary<string, Dictionary<string, VersionManifestEntry>> customResources)
        {
            Mod.Log.Debug?.Log(" --- LOADING UDS DROPSHIPS ---");
            bool hasDropshipDefs = customResources.TryGetValue(ModConsts.CUSTOM_RESOURCE_DROPSHIP_CONFIG, out Dictionary<string, VersionManifestEntry> dropshipDefEntries);
            if (hasDropshipDefs)
            {
                foreach (KeyValuePair<string, VersionManifestEntry> kvp in dropshipDefEntries)
                {
                    Mod.Log.Debug?.Log($"Loading UDSDropshipDef: {kvp.Key} from path: {kvp.Value.FilePath}");
                    try
                    {
                        string fileContent = File.ReadAllText(kvp.Value.FilePath);
                        Mod.Log.Trace?.Log($"Deserializing context to UDSDropshipDef:\n'{fileContent}'");
                        UDSDropshipDef dropshipDef = JsonConvert.DeserializeObject<UDSDropshipDef>(fileContent);

                        dropshipDef.Init();
                        bool isValid = dropshipDef.Validate();
                        if (isValid)
                        {
                            Mod.Log.Debug?.Log($"Adding UDSDropshipDef with ID: {dropshipDef.Description.Id} to available dropships.");
                            DropshipConfig newConfig = new() { CustomDropship = dropshipDef };
                            Mod.Config.Dropships.Add(dropshipDef.Description.Id, newConfig);

                            foreach (string statName in newConfig.AllHangarCapacityStats)
                            {
                                if (Mod.Config.AllHangarCapacityStats.Contains(statName))
                                {
                                    Mod.Log.Warning?.Log($"  -- Dropship hangarRow.capacityStat: {statName} already existes in another dropship def, are you sure you want this?");
                                }
                                else
                                {
                                    Mod.Config.AllHangarCapacityStats.Add(statName);
                                }
                            }
                        }
                        else
                        {
                            Mod.Log.Warning?.Log($"Dropship {dropshipDef?.Description?.Id} failed validation, skipping.!");
                            var jsonString = JsonConvert.SerializeObject(dropshipDef, Formatting.Indented, [new StringEnumConverter()]);
                            Mod.Log.Warning?.Log($" -- Generated object: {jsonString}");
                        }

                    }
                    catch (Exception ex)
                    {
                        Mod.Log.Warning?.Log("Failed to read UDSDropshipDef!", ex);
                    }
                }
            }
            else
            {
                Mod.Log.Error?.Log("No UDSDropshipDefs configured, mod will not function properly! Check your config.");
            }

            Mod.Log.Debug?.Log(" --- DONE ---");
        }

        private static void LoadUDSHangarRowDefs(Dictionary<string, Dictionary<string, VersionManifestEntry>> customResources)
        {
            Mod.Log.Debug?.Log(" --- LOADING UDS HANGAR DEFS ---");
            bool hasHangarDefs = customResources.TryGetValue(ModConsts.CUSTOM_RESOURCE_HANGAR_ROW, out Dictionary<string, VersionManifestEntry> hangarDefEntrries);
            if (hasHangarDefs)
            {
                foreach (KeyValuePair<string, VersionManifestEntry> kvp in hangarDefEntrries)
                {
                    Mod.Log.Debug?.Log($"Loading UDSHangarDef: {kvp.Key} from path: {kvp.Value.FilePath}");
                    try
                    {
                        string fileContent = File.ReadAllText(kvp.Value.FilePath);
                        Mod.Log.Trace?.Log($"Deserializing context to CustomCommandActionEffectsDef:\n'{fileContent}'");
                        UDSHangarRowDef hangarDef = JsonConvert.DeserializeObject<UDSHangarRowDef>(fileContent);

                        bool isValid = hangarDef.Validate();
                        if (isValid)
                        {
                            Mod.Log.Debug?.Log($"Adding UDSHangarDef with ID: {hangarDef.Description.Id} to available hangarDefs.");
                            Mod.Config.Hangars.Add(hangarDef.Description.Id, hangarDef);
                        }
                        else
                        {
                            Mod.Log.Warning?.Log($"UDSHangarDef {hangarDef?.Description?.Id} failed validation, skipping.!");
                        }
                    }
                    catch (Exception ex)
                    {
                        Mod.Log.Warning?.Log("Failed to read UDSHangarDef!", ex);
                    }
                }
            }
            else
            {
                Mod.Log.Warning?.Log("No UDSHangarDef provided, all units will be funneled into the main hangar");
            }
        }
    }
}
