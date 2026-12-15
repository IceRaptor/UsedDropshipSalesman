using BattleTech.Rendering;
using BattleTech.Rendering.MechCustomization;
using BattleTech.Save.SaveGameStructure;
using BattleTech.UI;
using CustomUnits;
using FluffyUnderware.DevTools.Extensions;
using HBS.Extensions;
using MonoMod.Core.Platforms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UsedDropshipSalesman.Defs;
using static FSM.StringStateMachine;
using static RootMotion.FinalIK.RagdollUtility;

namespace UsedDropshipSalesman.Helper
{
    internal record LeopardPrefabState
    {
        // Non-mutated references 
        public GameObject ParentGO;
        public GameObject EngineGlowGO;
        public GameObject EngineFlare1GO;
        public GameObject EngineFlare2GO;
        public GameObject EngineJet1GO;
        public GameObject EngineJet2GO;
        public GameObject RunningLightsRootGO;
        public GameObject DecalGO;

        public ArgoMainEngine ArgoEngineComp;
        public MeshRenderer BodyMRComp;
        public Material BodyMat;
        public ArgoController BodyArgoController;
        public SimpleCustomization CamoComp;

        public Vector3 GlowStartLocalPosition = Vector3.one;
        public Vector3 DecalStartPosition = Vector3.one;
        public Vector3 DecalStartLocalPosition = Vector3.one;
        public Quaternion DecalStartRotation = Quaternion.identity;
        public Quaternion DecalStartLocalRotation = Quaternion.identity;
        public Vector3 DecalStartLocalScale = Vector3.one;

        // Mutated state references 
        public List<ParticleSystem> DefaultAMECores = [];
        public List<Light> DefaultAMELights = [];
        public List<BTFlare> DefaultAMEFlares = [];


        public override string ToString()
        {
            return 
                $"ParentGO.name: {(ParentGO == null ? "NULL" : ParentGO?.name)}  " +
                $"EngineGlowGO.name: {(EngineGlowGO == null ? "NULL" : EngineGlowGO?.name)}  " +
                $"EngineJet1GO.name: {(EngineJet1GO == null ? "NULL" : EngineJet1GO.name)}  " +
                $"EngineFlare1GO.name: {(EngineFlare1GO == null ? "NULL" : EngineFlare1GO?.name)}  " +
                $"EngineJet2GO.name: {(EngineJet2GO == null ? "NULL" : EngineJet2GO?.name)}  " +
                $"EngineFlare2GO.name: {(EngineFlare2GO == null ? "NULL" : EngineFlare2GO?.name)}  " +
                $"RunningLightsRootGO.name: {(RunningLightsRootGO == null ? "NULL" : RunningLightsRootGO?.name)}  " +
                $"DecalGO.name: {(DecalGO == null ? "NULL" : DecalGO?.name)}  " +
                $"ArgoEngineComp is null? {ArgoEngineComp == null}  BodyMRComp is null? {BodyMRComp == null} " +
                $"BodyMat is null? {BodyMat == null}  CamoComp is null? {CamoComp == null} " +
                $"BodyArgoController is null? {BodyArgoController == null} " +
                $"DefaultAMECores == null? {DefaultAMECores == null}  DefaultAMECores.Size: {(DefaultAMECores != null ? DefaultAMECores?.Count : 0)} " +
                $"DefaultAMELights == null? {DefaultAMELights == null}  DefaultAMELights.Size: {(DefaultAMELights != null ? DefaultAMELights?.Count: 0)} " +
                $"DefaultAMEFlares == null? {DefaultAMEFlares == null}  DefaultAMEFlares.Size: {(DefaultAMEFlares != null ? DefaultAMEFlares?.Count : 0)} ";
        }
    }

    public static class DropshipHelper
    {

        internal static void OverlaySimGameDropshipMeshes(string dropshipId, DropshipConfig config)
        {
            OverlayDropshipMeshes(dropshipId, config, true);
        }

        internal static void OverlayBriefingDropshipMeshes(string dropshipId, DropshipConfig config)
        {
            OverlayDropshipMeshes(dropshipId, config, false);
        }

        // Mutates the HBS SimGame Leopard heirarchy to host the instantiated prefab. Skips creation if 
        //  the target GO already exists
        private static void OverlayDropshipMeshes(string dropshipId, DropshipConfig config, bool isSimGame)
        {
            // Fetch the prefab from the assetBundle that's already been loaded.
            var abm = ModState.DataManagerUnityInstance.DataManager.AssetBundleManager;
            var assetBundle = abm.GetLoadedAssetBundle(config.CustomDropship.Visuals.AssetBundleId);
            if (assetBundle == null)
            {
                Mod.Log.Info?.Log("Dropships not loaded, loading assetbundles and short-circuiting");
                if (isSimGame) { DropshipHelper.LoadAssetBundle(config, OverlaySimGameMeshes); }
                else { DropshipHelper.LoadAssetBundle(config, OverlayBriefingMeshes); }
                return;
            }
            else
            {
                if (isSimGame) { OverlaySimGameMeshes(config); }
                else { OverlayBriefingMeshes(config); }
            }
        }

        private static void OverlaySimGameMeshes(DropshipConfig config)
        {

            // Check for an existing instance of the prefab already attached to the HBS leopard 
            string dropshipRootName = ModConsts.DROPSHIP_GO_PREFIX_SIMGAME + config.CustomDropship.Visuals.AssetBundleId;
            LeopardPrefabState leopardPrefabState = ModState.SimGameLeopardState;

            // Try to find an existing instance
            GameObject existingGO = leopardPrefabState.ParentGO.FindFirstChildNamed(dropshipRootName);
            if (existingGO != null)
            {
                Mod.Log.Debug?.Log($"Dropship {dropshipRootName} GO already created, setting active.");
                existingGO.SetActive(true);
                return;
            }

            Mod.Log.Info?.Log($"Overlaying prefab: {config.CustomDropship.Visuals.PrefabPath} onto the SimGame leopard at gameObject: {dropshipRootName}");
            OverlayMeshes(config, leopardPrefabState, dropshipRootName);
        }

        private static void OverlayBriefingMeshes(DropshipConfig config)
        {
            string dropshipRootName = ModConsts.DROPSHIP_GO_PREFIX_BRIEFING + config.CustomDropship.Visuals.AssetBundleId;
            LeopardPrefabState leopardPrefabState = ModState.BriefingLeopardState;

            // Try to find an existing instance - VERY unlikely as briefing gets torn down constantly
            GameObject existingGO = leopardPrefabState.ParentGO.FindFirstChildNamed(dropshipRootName);
            if (existingGO != null)
            {
                Mod.Log.Debug?.Log($"Dropship {dropshipRootName} GO already created, setting active.");
                existingGO.SetActive(true);
                return;
            }

            Mod.Log.Info?.Log($"Overlaying prefab: {config.CustomDropship.Visuals.PrefabPath} onto the briefing leopard at gameObject: {dropshipRootName}");
            OverlayMeshes(config, leopardPrefabState, dropshipRootName);
        }
         
        // Combat representation is SO different, we're handling this by hand
        internal static void OverlayCombatMeshes(DropshipConfig config, GameObject leopardRootGO)
        {
            // The heirarchy is `chrPrfVhcl_leopard(Clone)` to a chrMdlVhcl_leopard. chrMdlVhcl only has a SkinnedMeshRenderer

            var abm = ModState.DataManagerUnityInstance.DataManager.AssetBundleManager;
            var prefabGO = abm.GetAssetFromBundle<GameObject>(config.CustomDropship.Visuals.PrefabPath, config.CustomDropship.Visuals.AssetBundleId);
            Mod.Log.Debug?.Log($"  AssetBundleId: {config.CustomDropship.Visuals.AssetBundleId}  prefabPath: {config.CustomDropship.Visuals.PrefabPath}");
            Mod.Log.Debug?.Log($"PREFAB_GO == null? {prefabGO == null}");

            GameObject leopardModelJRootGO = leopardRootGO.FindFirstChildNamed("j_Root");
            Mod.Log.Debug?.Log($"Instantiating prefab: {config.CustomDropship.Visuals.PrefabPath}");
            GameObject dropshipRootGO = new(ModConsts.DROPSHIP_GO_NAME_COMBAT);
            dropshipRootGO.transform.parent = leopardModelJRootGO.transform;
            dropshipRootGO.transform.position = leopardModelJRootGO.transform.position;
            dropshipRootGO.transform.rotation = leopardModelJRootGO.transform.rotation;
            dropshipRootGO.transform.localScale = Vector3.one;
            var dropshipGO = UnityEngine.Object.Instantiate(prefabGO, dropshipRootGO.transform);

            // TODO: Make this a config
            dropshipRootGO.transform.localEulerAngles = new(270f, 0f, 0f);

            // TODO: Note in docs you should set layer = 20 for visibility
            Mod.Log.Debug?.Log("Setting layer = 12 for all GameObjects");
            dropshipGO.gameObject.layer = ModConsts.HBS_LEOPARD_PREFAB_LAYER_COMBAT;
            var children = dropshipGO.GetComponentsInChildren<GameObject>();
            foreach (GameObject child in children)
            {
                child.gameObject.layer = ModConsts.HBS_LEOPARD_PREFAB_LAYER_COMBAT;
            }

            GameObject leopardModelGO = leopardRootGO.FindFirstChildNamed("chrMdlVhcl_leopard");
            SkinnedMeshRenderer leopardSkinnedMeshRenderer = leopardModelGO.GetComponent<SkinnedMeshRenderer>();
            Material leopardMaterial = leopardSkinnedMeshRenderer.material;

            // Update the mesh to use the battletech shader
            Mod.Log.Debug?.Log("Updating shader for materials to BTS shader");
            var dropship_mats = dropshipGO.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer childMeshRenderer in dropship_mats)
            {
                Mod.Log.Trace?.Log($"Setting shader to BT shader for render: {childMeshRenderer.gameObject.name}");
                childMeshRenderer.material.shader = leopardMaterial.shader;
                childMeshRenderer.gameObject.layer = ModConsts.HBS_LEOPARD_PREFAB_LAYER_COMBAT;
            }

            //// Find the Animator component, if applicable
            //Animator animator = dropshipGO.GetComponentInChildren<Animator>();
            //if (animator != null)
            //{
            //    Mod.Log.Debug?.Log($"Identified animator component on GO: {animator.gameObject.name}");
            //    ModState.CustomAnimator = animator;
            //    animator.enabled = true;
            //}

            // Transfer the camo pattern texture
            //Mod.Log.Debug?.Log("Updating camo holder texture.");
            //GameObject camoholderGO = dropshipGO.FindFirstChildNamed("camoholder");
            //MeshRenderer camoMeshRenderer = camoholderGO.GetComponent<MeshRenderer>();
            //MechCustomization leopardMechCustomizationComp = leopardRootGO.GetComponent<MechCustomization>();
            //leopardMechCustomizationComp.paintScheme.paintSchemeTex = (Texture2D)camoMeshRenderer.material.mainTexture;
            //leopardMechCustomizationComp.UpdateHeraldry();

            leopardModelGO.SetActive(false);

            ModState.CombatDropshipRootGO = dropshipRootGO;
            dropshipRootGO.SetActive(true);
        }

        private static void OverlayMeshes(DropshipConfig config, LeopardPrefabState leopardPrefabState, string dropshipRootName)
        {
            var abm = ModState.DataManagerUnityInstance.DataManager.AssetBundleManager;

            // Before updating the ship meshes, disable the ArgoController to prevent NREs at BattleTech.ArgoController.Update
            leopardPrefabState.BodyArgoController.isLoading = true;

            var prefabGO = abm.GetAssetFromBundle<GameObject>(config.CustomDropship.Visuals.PrefabPath, config.CustomDropship.Visuals.AssetBundleId);
            Mod.Log.Debug?.Log($"  AssetBundleId: {config.CustomDropship.Visuals.AssetBundleId}  prefabPath: {config.CustomDropship.Visuals.PrefabPath}");
            Mod.Log.Debug?.Log($"PREFAB_GO == null? {prefabGO == null}");

            // Check for an existing game object to avoid the duplicate bug
            GameObject existingDropshipRootGO = prefabGO.FindFirstChildNamed(dropshipRootName);
            if (existingDropshipRootGO != null && existingDropshipRootGO.activeInHierarchy)
            {
                Mod.Log.Warning.Log($"GO: {dropshipRootName} already exists, skipping!");
                return;
            }

            Mod.Log.Debug?.Log($"Instantiating prefab: {config.CustomDropship.Visuals.PrefabPath}");
            GameObject dropshipRootGO = new(dropshipRootName);
            dropshipRootGO.transform.parent = leopardPrefabState.ParentGO.transform;
            dropshipRootGO.transform.position = leopardPrefabState.ParentGO.transform.position;
            dropshipRootGO.transform.rotation = leopardPrefabState.ParentGO.transform.rotation;
            dropshipRootGO.transform.localScale = Vector3.one;
            var dropshipGO = UnityEngine.Object.Instantiate(prefabGO, dropshipRootGO.transform);

            // HBS scenes expect layer = 20 for these to be visible. Force the issue.
            // TODO: Note in docs you should set layer = 20 for visibility
            Mod.Log.Debug?.Log("Setting layer = 20 for all GameObjects");
            dropshipGO.gameObject.layer = ModConsts.HBS_LEOPARD_PREFAB_LAYER_SIMGAME;
            var children = dropshipGO.GetComponentsInChildren<GameObject>();
            foreach (GameObject child in children)
            {
                child.gameObject.layer = ModConsts.HBS_LEOPARD_PREFAB_LAYER_SIMGAME;
            }

            // Update the mesh to use the battletech shader
            Mod.Log.Debug?.Log("Updating shader for materials to BTS shader");
            var dropship_mats = dropshipGO.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer childMeshRenderer in dropship_mats)
            {
                Mod.Log.Trace?.Log($"Setting shader to BT shader for render: {childMeshRenderer.gameObject.name}");
                childMeshRenderer.material.shader = leopardPrefabState.BodyMat.shader;
                childMeshRenderer.gameObject.layer = ModConsts.HBS_LEOPARD_PREFAB_LAYER_SIMGAME;
            }

            // Find the Animator component, if applicable
            Animator animator = dropshipGO.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                Mod.Log.Debug?.Log($"Identified animator component on GO: {animator.gameObject.name}");
                ModState.CustomAnimator = animator;
                animator.enabled = true;
            }

            // Transfer the camo pattern texture
            Mod.Log.Debug?.Log("Updating camo holder texture."); 
            GameObject camoholderGO = dropshipGO.FindFirstChildNamed("camoholder");
            MeshRenderer camoMeshRenderer = camoholderGO.GetComponent<MeshRenderer>();
            leopardPrefabState.CamoComp.paintSchemeTex = (Texture2D)camoMeshRenderer.material.mainTexture;
            leopardPrefabState.CamoComp.UpdateHeraldry();

            // Update the engines
            leopardPrefabState.ArgoEngineComp.gameObject.SetActive(false);

            List<ParticleSystem> newEngineCores = [];
            List<Light> newEngineLights = [];
            List<BTFlare> newEngineFlares = [];
            Mod.Log.Debug?.Log("Updating engine attaches");
            foreach (String ap_name in config.CustomDropship.Visuals.AttachesEngines)
            {
                var attach_point = dropshipGO.FindFirstChildNamed(ap_name);
                if (attach_point == null)
                {
                    Mod.Log.Warning?.Log($"Configuration error - engine_jet attach_point: {ap_name} could not be found in the prefab!");
                    continue;
                }

                // Create a new engine jet
                var newEngineJet = UnityEngine.Object.Instantiate(leopardPrefabState.EngineJet1GO);
                newEngineJet.name = $"engine_jet_{ap_name}";
                newEngineJet.transform.parent = attach_point.transform;
                newEngineJet.transform.position = attach_point.transform.position;
                newEngineJet.transform.rotation = leopardPrefabState.EngineJet1GO.transform.rotation;
                newEngineJet.transform.localPosition = Vector3.zero;
                newEngineJet.transform.localScale = Vector3.one;
                Mod.Log.Trace?.Log($"  Created newEngineJet: {newEngineJet.name}");
                newEngineJet.SetActive(true);
                newEngineCores.Add(newEngineJet.GetComponent<ParticleSystem>());

                // Create a new point flare
                var newEngineFlare = UnityEngine.Object.Instantiate(leopardPrefabState.EngineFlare1GO);
                newEngineFlare.name = $"engine_flare_{ap_name}";
                newEngineFlare.transform.parent = attach_point.transform;
                newEngineFlare.transform.position = attach_point.transform.position;
                newEngineFlare.transform.rotation = leopardPrefabState.EngineFlare1GO.transform.rotation;
                newEngineFlare.transform.localPosition = Vector3.zero;
                newEngineFlare.transform.localScale = Vector3.one;
                newEngineFlare.SetActive(true);
                Mod.Log.Trace?.Log($"  Created newEngineFlare: {newEngineFlare.name}");
                newEngineLights.Add(newEngineFlare.GetComponent<Light>());
                newEngineFlares.Add(newEngineFlare.GetComponent<BTFlare>());

                Mod.Log.Trace?.Log($"Instantiated duplicate engine_jet {newEngineJet.name} at {attach_point.name} with position: {attach_point.transform.position}");
            }
            leopardPrefabState.ArgoEngineComp.engineCores = newEngineCores.ToArray();
            leopardPrefabState.ArgoEngineComp.engineLights = newEngineLights.ToArray();
            leopardPrefabState.ArgoEngineComp.engineFlares = newEngineFlares.ToArray();

            // Move the engine glow
            Mod.Log.Debug?.Log("Updating engine glow");
            var ap_engineGlow = dropshipGO.FindFirstChildNamed(config.CustomDropship.Visuals.AttachEngineGlow);
            if (ap_engineGlow != null)
            {
                leopardPrefabState.EngineGlowGO.transform.parent = ap_engineGlow.transform;
                leopardPrefabState.EngineGlowGO.transform.localPosition = Vector3.zero;
            }
            else
            {
                Mod.Log.Warning?.Log($"Configuration error - engine_glow attach_point: {config.CustomDropship.Visuals.AttachEngineGlow} could not be found in the prefab!");
            }
            
            leopardPrefabState.ArgoEngineComp.gameObject.SetActive(true);

            // Move the decal
            Mod.Log.Debug?.Log($"Moving company decal to: '{config?.CustomDropship?.Visuals?.AttachDecal}'");
            var ap_decal = dropshipGO.FindFirstChildNamed(config.CustomDropship.Visuals.AttachDecal);
            Mod.Log.Trace?.Log($"ap_decal == null ? {ap_decal == null}  ap_decal.transform == null ? {ap_decal?.transform == null}");
            if (ap_decal != null)
            {
                // We cannot instantiate a new decal, it doesn't seem to take. Instead, move the existing decal around.
                // Decal notes = x,z scale influence 2d size, y scale influences 'depth'
                Mod.Log.Trace?.Log($"leopardPrefabState == null ? {leopardPrefabState == null}  lps.DecalGO == null ? {leopardPrefabState?.DecalGO == null}");

                // Parent off the attach-point's parent, not the actual attach point. This will ensure we can copy the positional and scale data from the attach_point
                leopardPrefabState.DecalGO.transform.parent = ap_decal.transform.parent;
                leopardPrefabState.DecalGO.transform.localPosition = ap_decal.transform.localPosition;
                leopardPrefabState.DecalGO.transform.localRotation = ap_decal.transform.localRotation;
                leopardPrefabState.DecalGO.transform.localScale = ap_decal.transform.localScale;

                // Re-enable if we're configured to use it. This will force a heraldry redraw which we need

                leopardPrefabState.DecalGO.SetActive(true);
                Mod.Log.Info?.Log("Updated DecalGO positions");
            }
            else
            {
                Mod.Log.Warning?.Log($"Configuration error - attach_decal attach_point: {config?.CustomDropship?.Visuals?.AttachDecal} could not be found in the prefab!");
            }


            leopardPrefabState.BodyArgoController.isLoading = false;
            dropshipRootGO.SetActive(true);

            Mod.Log.Info?.Log("Overlay complete.");
        }

        internal static void ToggleSimLeopardVisiblity(bool show = false)
        {
            if (ModState.SimGameLeopardState == null)
            {
                Mod.Log.Error?.Log("Unable to ref SimGameLeopardState, this should never happen!");
                return;
            }

            // Cleanup existing UDS_ objects
            Transform leopardChildT = ModState.SimGameLeopardState.ParentGO.transform;
            foreach (Transform childT in leopardChildT)
            {
                if (!String.IsNullOrEmpty(childT.name) && childT.name.StartsWith(ModConsts.DROPSHIP_GO_PREFIX_SIMGAME))
                {
                    // Before destroying the object, re-parent any objects that need to move back to the leopard.
                    // EngineGlow & Decal are examples of this
                    ModState.SimGameLeopardState.DecalGO.transform.parent = ModState.SimGameLeopardState.ParentGO.transform;
                    ModState.SimGameLeopardState.EngineGlowGO.transform.parent = ModState.SimGameLeopardState.ParentGO.transform;

                    childT.gameObject.Destroy();
                }
            }

            Mod.Log.Debug?.Log($"Updating HBS Leopard mesh to be visible: {show} for simgame");
            DropshipHelper.ToggleLeopardVisibility(ModState.SimGameLeopardState, show);
        }
        internal static void ToggleBriefingLeopardVisbility(bool show = false)
        {
            if (ModState.BriefingLeopardState == null)
            {
                Mod.Log.Error?.Log("Unable to ref BriefingLeopardState, this should never happen!");
                return;
            }

            Mod.Log.Debug?.Log($"Updating HBS Leopard mesh to be visible: {show} for briefing");
            DropshipHelper.ToggleLeopardVisibility(ModState.BriefingLeopardState, show);
        }

        private static void ToggleLeopardVisibility(LeopardPrefabState prefabState, bool show = false)
        {
            if (prefabState == null)
            {
                Mod.Log.Warning?.Log($"Failed to find a prefabState to manipulate, fast-failing!");
                return;
            }
            Mod.Log.Debug?.Log($"PrefabState = {prefabState}");

            Mod.Log.Debug?.Log($"Updating engine lights");
            if (show)
            {
                // Reset the argoEngineState to default values
                prefabState.ArgoEngineComp.engineCores = prefabState.DefaultAMECores.ToArray();
                prefabState.ArgoEngineComp.engineLights = prefabState.DefaultAMELights.ToArray();
                prefabState.ArgoEngineComp.engineFlares = prefabState.DefaultAMEFlares.ToArray();

                // Reset the glow
                prefabState.EngineGlowGO.transform.localPosition = prefabState.GlowStartLocalPosition;

                // Reset the decal to the default values
                prefabState.DecalGO.transform.localPosition = prefabState.DecalStartLocalPosition;
                prefabState.DecalGO.transform.localRotation = prefabState.DecalStartLocalRotation;
                prefabState.DecalGO.transform.localScale = prefabState.DecalStartLocalScale;
            }

            // Show/hide  the body
            prefabState.BodyMRComp.enabled = show;
            prefabState.EngineFlare1GO.SetActive(show);
            prefabState.EngineFlare2GO.SetActive(show);
            prefabState.EngineJet1GO.SetActive(show);
            prefabState.EngineJet2GO.SetActive(show);
            prefabState.RunningLightsRootGO.SetActive(show);
            prefabState.DecalGO.SetActive(show);

            Mod.Log.Debug?.Log($"Done updating leopard visibility");
        }

        internal static void BuildSimLeopardState(SimGameSpaceController sgsc)
        {
            GameObject leopardPrefabGO = sgsc.leopard.gameObject;
            Mod.Log.Debug?.Log($"Building leopardState for SimGame scene with leopardGO: '{leopardPrefabGO?.name}'");
            ModState.SimGameLeopardState = BuildLeopardState(leopardPrefabGO);
            if (ModState.SimGameLeopardState != null) { Mod.Log.Debug?.Log($"SimGameLeopardState is: {ModState.SimGameLeopardState}"); }
            else { Mod.Log.Debug?.Log($"  SimGameLeopardState == null!"); }
        }
        internal static void BuildBriefingLeopardState(ArgoController leopardArgoController)
        {
            GameObject leopardPrefabGO = leopardArgoController?.gameObject;
            Mod.Log.Debug?.Log($"Building leopardState for Briefing scene with leopardGO: '{leopardPrefabGO?.name}'");
            ModState.BriefingLeopardState = BuildLeopardState(leopardPrefabGO);
            if (ModState.BriefingLeopardState != null) { Mod.Log.Debug?.Log($"BriefingLeopardState is: {ModState.BriefingLeopardState}");  }
            else { Mod.Log.Debug?.Log($"  BriefingLeopardState == null!");  }
        }

        // Called during mod startup to populate the SinGame leopard state
        private static LeopardPrefabState BuildLeopardState(GameObject leopardPrefabGO)
        {
            LeopardPrefabState state = new()
            {
                ParentGO = leopardPrefabGO,
                BodyMRComp = leopardPrefabGO.GetComponent<MeshRenderer>(),
                BodyArgoController = leopardPrefabGO.GetComponent<ArgoController>(),
                CamoComp = leopardPrefabGO.GetComponent<SimpleCustomization>()
            };
            state.BodyMat = state.BodyMRComp.material;

            foreach (Transform childT in leopardPrefabGO.transform)
            {
                if (childT.name.Equals("engineSpread (1)", StringComparison.InvariantCultureIgnoreCase))
                {
                    state.EngineGlowGO ??= childT.gameObject;
                    state.GlowStartLocalPosition = childT.localPosition;
                    childT.gameObject.SetActive(true);
                }
                else if (childT.name.StartsWith("Point Light", StringComparison.InvariantCultureIgnoreCase))
                {
                    // Lights for the engine
                    state.EngineFlare1GO ??= childT.gameObject;
                    state.EngineFlare2GO ??= childT.gameObject;
                    childT.gameObject.SetActive(false);
                }
                else if (childT.name.Equals("jetFlames", StringComparison.InvariantCultureIgnoreCase))
                {
                    // Should be the jet plumes of engines
                    state.EngineJet1GO ??= childT.gameObject;
                    childT.gameObject.SetActive(false);
                }
                else if (childT.name.Equals("jetFlames (1)", StringComparison.InvariantCultureIgnoreCase))
                {
                    // Should be the jet plumes of engines
                    state.EngineJet2GO ??= childT.gameObject;
                    childT.gameObject.SetActive(false);
                }
                else if (childT.name.Equals("LeopardEngine", StringComparison.InvariantCultureIgnoreCase))
                {
                    // Component that controls engines
                    state.ArgoEngineComp ??= childT.gameObject.GetComponent<ArgoMainEngine>();
                }
                else if (childT.name.Equals("GameObject", StringComparison.InvariantCultureIgnoreCase))
                {
                    // Should be the running lights
                    state.RunningLightsRootGO ??= childT.gameObject;
                    childT.gameObject.SetActive(false);
                }
                else if (childT.name.Equals("BattleTech Decal (1)", StringComparison.InvariantCultureIgnoreCase))
                {
                    // Should be the decal attachment
                    state.DecalGO ??= childT.gameObject;
                    // Capture it's original state, since we have to move it around
                    state.DecalStartPosition = childT.transform.position;
                    state.DecalStartLocalPosition = childT.transform.localPosition;
                    state.DecalStartRotation = childT.transform.rotation;
                    state.DecalStartLocalRotation = childT.transform.localRotation;
                    state.DecalStartLocalScale = childT.transform.localScale;
                }
            }

            if (state.ArgoEngineComp != null)
            {
                state.DefaultAMECores = [.. state.ArgoEngineComp.engineCores];
                state.DefaultAMELights = [.. state.ArgoEngineComp.engineLights];
                state.DefaultAMEFlares = [.. state.ArgoEngineComp.engineFlares];
            }

            return state;
        }

        public static void LoadAssetBundle(DropshipConfig config, Action<DropshipConfig> callback)
        {
            if (ModState.AssetsBeingLoaded.Contains(config?.CustomDropship?.Visuals?.AssetBundleId))
            {
                Mod.Log.Warning?.Log($"Dropship assetbundle: '{config?.CustomDropship?.Visuals?.AssetBundleId}' already being loaded, skipping this request.");
                return;
            }

            Mod.Log.Info?.Log($"Loading assetBundle '{config?.CustomDropship?.Visuals?.AssetBundleId}' for dropship: '{config?.CustomDropship?.Description?.Id}'");
            var abm = ModState.DataManagerUnityInstance.DataManager.AssetBundleManager;
            void onLoaded(AssetBundle ab)
            {
                Mod.Log.Debug?.Log($" -- Loaded assetBundleId: '{ab.name}'");

                var assetBundle = abm.GetLoadedAssetBundle(ab.name);
                Mod.Log.Trace?.Log($" -- All assets in bundle: '{ab.name}'");
                foreach (string n in assetBundle.GetAllAssetNames())
                {
                    Mod.Log.Trace?.Log($"  ---- {n}");
                }

                if (ModState.AssetsBeingLoaded.Contains(ab.name))
                {
                    // Unlock other loads
                    Mod.Log.Debug?.Log($"Removing loading lock for assetBundle: '{ab.name}'");
                    ModState.AssetsBeingLoaded.Remove(ab.name);
                }

                callback(config);
            }
            abm.RequestBundle(config.CustomDropship.Visuals.AssetBundleId, onLoaded);
        }

    }
}
