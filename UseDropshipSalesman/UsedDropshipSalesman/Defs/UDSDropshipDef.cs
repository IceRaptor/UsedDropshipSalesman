using JwTweaks.Data;
using JwTweaks.Features;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UsedDropshipSalesman.Helper;

namespace UsedDropshipSalesman.Defs
{
    [JsonObject]
    public class UDSDropshipDef
    {
        [JsonRequired]
        public DropshipDescription Description { get; set; }
        [JsonRequired]
        public DropshipVisuals Visuals { get; set; }
        public DropshipCosts Costs { get; set; }
        public DropshipBerths Berths { get; set;  }
        public DropshipRequirements Requirements { get; set; }
        public List<DropshipHangarRow> HangarBays { get; set; }
        public DropshipDropBays DropBays { get; set; }
        [JsonRequired]
        public List<DropshipUpgradeCategory> Upgrades { get; set; }
        
        public void Init()
        {
            if (this.Visuals != null && this.Visuals.CombatVisuals != null)
            {
                if (this.Visuals.CombatVisuals.LocalPosition != null && this.Visuals.CombatVisuals.LocalPosition.Count == 3)
                {
                    this.Visuals.CombatVisuals.LocalPositionV = new Vector3
                    {
                        x = this.Visuals.CombatVisuals.LocalPosition[0],
                        y = this.Visuals.CombatVisuals.LocalPosition[1],
                        z = this.Visuals.CombatVisuals.LocalPosition[2]
                    };
                }

                if (this.Visuals.CombatVisuals.LocalScale != null && this.Visuals.CombatVisuals.LocalScale.Count == 3)
                {
                    this.Visuals.CombatVisuals.LocalScaleV = new Vector3
                    {
                        x = this.Visuals.CombatVisuals.LocalScale[0],
                        y = this.Visuals.CombatVisuals.LocalScale[1],
                        z = this.Visuals.CombatVisuals.LocalScale[2]
                    };
                }

                if (this.Visuals.CombatVisuals.LocalRotationEuler != null && this.Visuals.CombatVisuals.LocalRotationEuler.Count == 3)
                {
                    this.Visuals.CombatVisuals.LocalRotationEulerV = new Vector3
                    {
                        x = this.Visuals.CombatVisuals.LocalRotationEuler[0],
                        y = this.Visuals.CombatVisuals.LocalRotationEuler[1],
                        z = this.Visuals.CombatVisuals.LocalRotationEuler[2]
                    };
                }


            }
        }

        public bool Validate()
        {
            bool isValid = true;

            if (this.Description == null || this.Description.Id == null) 
            {
                Mod.Log.Debug?.Log("CustomDropship has no description field or ID!");
                isValid = false; 
            }
            Mod.Log.Debug?.Log($"Validating CustomDropshipDef with id: {this.Description.Id}");

            if (this.Visuals == null)
            {
                Mod.Log.Debug?.Log("Dropship Visuals not defined!");
                isValid = false;
            }
            else if (String.IsNullOrEmpty(this.Visuals.AssetBundleId))
            {
                Mod.Log.Debug?.Log("CustomDropship missing assetBundleID!");
                isValid = false;
            }
            else if (String.IsNullOrEmpty(this.Visuals.PrefabPath) && !this.Visuals.AssetBundleId.StartsWith("HBS_"))
            {
                Mod.Log.Debug?.Log("CustomDropship with custom assetbundle missing prefabPath!");
                isValid = false;
            }

            // TODO: Validate default ID is present
            // TODO: Soft validate expected values

            // Validate dropbays
            if (this.DropBays == null)
            {
                Mod.Log.Debug?.Log("Dropship dropBays not defined!");
            }
            else if (this.DropBays?.Labels?.Length != this.DropBays?.Slots?.Length)
            {
                Mod.Log.Warning?.Log("Dropship dropBays labels and slots do not match, is not valid!");
            }

            if (this.Upgrades == null || this.Upgrades.Count <= 1)
            {
                Mod.Log.Debug?.Log("CustomDropship has no upgrades!");
                isValid = false;
            }

            return isValid;
        }
    }

    public record DropshipDescription
    {
        public string Id;
        public string Name;
        public string Icon;
    }

    public record CombatVisuals
    {
        public bool VerticalLanding;
        
        public List<float> LocalPosition;
        internal Vector3 LocalPositionV;
        
        public List<float> LocalScale;
        internal Vector3 LocalScaleV;

        public List<float> LocalRotationEuler;
        internal Vector3 LocalRotationEulerV;
    }

    public record DropshipVisuals
    {
        public String AssetBundleId;
        public String PrefabPath;
        public String AttachEngineGlow;
        public String AttachDecal;
        public List<String> AttachesEngines;

        public CombatVisuals CombatVisuals;
    }

    public record DropshipRequirements
    {
        public String eventTag;
        public int FactionReputation;
        public bool MustBeAllied = false;
        public String[] PlanetTags = [];
    }

    public record DropshipHangarRow
    {
        public String rowId;
        public String rowLabel;
        public String hangarRowDef;
        public String capacityStat;
    }

    public record DropshipCosts
    {
        public int Purchase;
        public int Upkeep;
        public int Drop;
    }

    public record DropshipBerths
    {
        public int BasePilots;
        public int MaxPilots;
    }

    public record DropshipDropBays
    {
        public String[] Labels;
        public int BaseTonnage;
        public int MaxTonnage;
        public String[][] Slots;
    }

    public record DropshipUpgradeCategory
    {
        public string CategoryId;
        public string HeaderText;
        public string Icon;
        public List<DropshipUpgradeSystem> Systems;
    }

    public record DropshipUpgradeSystem
    {
        public string SystemId;
        public string HeaderText;
        public List<string> innateUpgrades;
        public List<string> optionalUpgrades;

        // Derived from argoUpgradeDefs
        public List<DropshipUpgradeItem> ItemUpgrades;

    }

    public record DropshipUpgradeItem
    {
        public string Name;
        public string Description;
        public string Icon;
    }

}
