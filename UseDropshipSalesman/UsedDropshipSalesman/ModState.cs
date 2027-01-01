using BattleTech.Data;
using BattleTech.UI;
using System.Collections.Generic;
using UnityEngine;
using UsedDropshipSalesman.Helper;
using UsedDropshipSalesman.UI;

namespace UsedDropshipSalesman
{

    internal static class ModState
    {

        // -- Travel State for alignment purposes
        internal static SimGameTravelStatus CurrentTravelStatus = new();
        internal static SimGameSpaceController SimGameSpaceController = null;
        internal static DataManagerUnityInstance DataManagerUnityInstance= null;

        // Visuals state
        internal static LeopardPrefabState SimGameLeopardState = null;
        internal static LeopardPrefabState BriefingLeopardState = null;
        internal static Animator CustomAnimator = null;

        internal static GameObject CombatDropshipRootGO = null;

        // Upgrades state
        internal static bool HasCustomUpgradeScreen = false;

        // UI Stage
        internal static MechBayRowGroupWidget UDSMechBay_BayGroupWidget = null;

        // Combat state
        internal static Lance SeqSupportLance = null;
        internal static UDSDropshipCombatFrame UDSCombatFrame = null;
        internal static Ability ActivatedTeamAbility = null;

        internal static string CombatButton_1_AbilityDefId = null;
        internal static string CombatButton_2_AbilityDefId = null;
        internal static string CombatButton_3_AbilityDefId = null;
        internal static string CombatButton_4_AbilityDefId = null;

        // State for asset bundle loading
        internal static List<string> AssetsBeingLoaded = [];

        internal static void Reset(bool afterCombat)
        {
            if (afterCombat)
            {
                SeqSupportLance = null;
                UDSCombatFrame = null;
                ActivatedTeamAbility = null;
                CombatButton_1_AbilityDefId = null;
                CombatButton_2_AbilityDefId = null;
                CombatButton_3_AbilityDefId = null;
                CombatButton_4_AbilityDefId = null;
            }
            else
            {
                // Reinitialize state
                CurrentTravelStatus = SimGameTravelStatus.IN_SYSTEM;
            }
        }

    }

}
