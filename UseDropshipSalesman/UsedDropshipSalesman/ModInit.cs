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
        public const string ModLabel = "USEDDROPSHIP";

        internal static NullableLogger Log = NullableLogger.GetLogger("UsedDropshipSalesman", NullableLogger.TraceLogLevel);
        internal static string ModDir;
        internal static ModConfig Config;
        internal static ModText LocalizedText;
        public static UDSSaveData ModSaveData = new();

        //public static readonly Random Random = new Random();

        public static void Init(string modDirectory, string settingsJSON)
        {
            ModDir = modDirectory;

            Exception settingsE = null;
            try
            {
                string settingsFile = Path.Combine(modDirectory, "settings.json");
                using StreamReader reader = new(settingsFile);
                string settingsText = reader.ReadToEnd();
                Mod.Config = JsonConvert.DeserializeObject<ModConfig>(settingsText);
            }
            catch (Exception e)
            {
                settingsE = e;
                Mod.Config = new ModConfig();
            }

            Assembly asm = Assembly.GetExecutingAssembly();
            FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(asm.Location);
            Log.Info?.Log($"AssemblyVersion: {fvi.FileVersion}");

            // Initialize the mod settings
            Mod.Config.Init();

            Log.Debug?.Log($"ModDir is:{modDirectory}");
            Log.Debug?.Log($"mod.json settings are:({settingsJSON})");

            if (settingsE != null)
            {
                Log.Info?.Log($"ERROR reading settings file! Error was: {settingsE}");
            }
            else
            {
                Log.Info?.Log($"INFO: No errors reading settings file.");
            }

            // Read localization
            string localizationPath = Path.Combine(ModDir, "./localization.json");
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

            CustomHangarHelper.SetConstraints(constraints, Mod.ModLabel);

            // Load the dropship and action configs
            if (customResources != null && customResources.Count > 0)
            {

                Mod.Log.Debug?.Log(" --- LOADING CUSTOM DROPSHIPS ---");
                customResources.TryGetValue(ModConsts.CUSTOM_RESOURCE_DROPSHIP_CONFIG, out Dictionary<string, VersionManifestEntry> dropshipConfigEntries);
                foreach (KeyValuePair<string, VersionManifestEntry> kvp in dropshipConfigEntries)
                {
                    Mod.Log.Debug?.Log($"Loading customDropshipDef: {kvp.Key} from path: {kvp.Value.FilePath}");
                    try
                    { 
                        string fileContent = File.ReadAllText(kvp.Value.FilePath);
                        Mod.Log.Trace?.Log($"Deserializing context to CustomDropshipDef:\n'{fileContent}'");
                        CustomDropshipDef dropshipDef = JsonConvert.DeserializeObject<CustomDropshipDef>(fileContent);

                        bool isValid = dropshipDef.Validate();
                        if (isValid)
                        {
                            Mod.Log.Debug?.Log($"Adding dropshipDef with ID: {dropshipDef.Description.Id} to available dropships.");
                            DropshipConfig newConfig = new() { CustomDropship = dropshipDef };
                            Mod.Config.Dropships.Add(dropshipDef.Description.Id, newConfig);

                        }
                        else
                        {
                            Mod.Log.Warning?.Log($"Dropship {dropshipDef?.Description?.Id} failed validation, skipping.!");
                            var jsonString = JsonConvert.SerializeObject(dropshipDef, Formatting.Indented, 
                                new JsonConverter[] { new StringEnumConverter() });
                            Mod.Log.Warning?.Log($" -- Generated object: {jsonString}");
                        }

                    }
                    catch (Exception ex)
                    {
                        Mod.Log.Warning?.Log("Failed to read custom dropship!", ex);
                    }
                }
                Mod.Log.Debug?.Log(" --- DONE ---");

                Mod.Log.Debug?.Log(" --- LOADING CUSTOM COMMAND ACTIONS ---");
                customResources.TryGetValue(ModConsts.CUSTOM_RESOURCE_COMMAND_ACTION_EFFECTS, out Dictionary<string, VersionManifestEntry> actionConfigEntries);
                foreach (KeyValuePair<string, VersionManifestEntry> kvp in actionConfigEntries)
                {
                    Mod.Log.Debug?.Log($"Loading CustomCommandActionEffectsDef: {kvp.Key} from path: {kvp.Value.FilePath}");
                    try
                    {
                        string fileContent = File.ReadAllText(kvp.Value.FilePath);
                        Mod.Log.Trace?.Log($"Deserializing context to CustomCommandActionEffectsDef:\n'{fileContent}'");
                        CustomCommandActionEffectsDef commandActionDef = JsonConvert.DeserializeObject<CustomCommandActionEffectsDef>(fileContent);
                        foreach (JObject jObject in commandActionDef.EffectsData)
                        {
                            EffectData effectData = new();
                            effectData.FromJSON(jObject.ToString());
                            commandActionDef.Effects.Add(effectData);
                        }

                        bool isValid = commandActionDef.Validate();
                        if (isValid)
                        {
                            Mod.Log.Debug?.Log($"Adding customCommandActionEffectsDef with ID: {commandActionDef.Description.Id} to available commandActions.");
                            Mod.Config.CommandActionEffects.Add(commandActionDef.Description.Id, commandActionDef);

                        }
                        else
                        {
                            Mod.Log.Warning?.Log($"customCommandActionEffectsDef {commandActionDef?.Description?.Id} failed validation, skipping.!");
                        }
                    }
                    catch (Exception ex)
                    {
                        Mod.Log.Warning?.Log("Failed to read custom command action!", ex);
                    }
                }
                Mod.Log.Debug?.Log(" --- DONE ---");

            }

            // Make sure to log the config after everything loads and is defaulted
            Mod.Config.LogConfig();

        }
    }
}
