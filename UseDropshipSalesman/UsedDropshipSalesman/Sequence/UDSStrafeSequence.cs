using HBS.Math;
using HBS.Util;
using IRBTModUtils;
using IRBTModUtils.Extension;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace UsedDropshipSalesman.Sequence
{
    internal class UDSStrafeSequence : MultiSequence
    {
        private enum SequenceState
        {
            None,
            Incoming,
            Strafing,
            Finished
        }

        private Vector3 zeroStartPos;

        private Vector3 zeroEndPos;

        private SequenceState state;

        private float timeInCurrentState;

        private float timeSinceLastAttack;

        private const float speed = 150f;

        private const float timeIncoming = 6f;

        private const float horizMultiplier = 4f;

        private const float timeBetweenAttacks = 0.35f;

        public AbstractActor Attacker { get; private set; }

        public Vector3 StartPos { get; private set; }

        public Vector3 EndPos { get; private set; }

        public float Radius { get; private set; }

        private List<AbstractActor> AllTargets { get; set; }

        private List<Weapon> StrafeWeapons { get; set; }

        private float HeightOffset { get; set; }

        private float MinWeaponRange { get; set; }

        private Vector3 Velocity { get; set; }

        public override bool IsValidMultiSequenceChild => false;

        public override bool IsParallelInterruptable => false;

        public override bool IsCancelable => false;

        public override bool IsComplete => state == SequenceState.Finished;

        public UDSStrafeSequence(AbstractActor attacker, Vector3 positionA, Vector3 positionB, float radius)
            : base(attacker.Combat)
        {
            Attacker = attacker;
            StartPos = positionA;
            EndPos = positionB;
            Radius = radius;
            state = SequenceState.None;
            Mod.Log.Info?.Log($"UDSStrafeSequence::Created with source: {attacker?.DisplayName} at startPosition: {StartPos} and endPos: {EndPos} with radius: {radius}");
        }

        private void SetState(SequenceState newState)
        {
            if (state == newState)
            {
                return;
            }
            state = newState;
            timeInCurrentState = 0f;
            switch (newState)
            {
                case SequenceState.Incoming:
                    {
                        zeroStartPos = StartPos;
                        zeroStartPos.y = 0f;
                        zeroEndPos = EndPos;
                        zeroEndPos.y = 0f;
                        
                        Vector3 vector = zeroEndPos - zeroStartPos;
                        vector.Normalize();
                        Velocity = vector * 150f;
                        Quaternion rotation = Quaternion.LookRotation(vector);
                        Quaternion rotation2 = Quaternion.LookRotation(Vector3.forward * 5f + Vector3.down * 1f);

                        CalcTargets();
                        GetWeaponsForStrafe();

                        // Sets height based upon weapon loadout
                        Vector3 position = CalcStartPos();
                        SetPosition(position, rotation);

                        SetCamera(CameraControl.Instance.ShowActorCam(Attacker, rotation2, 30f), base.MessageIndex);
                        Mod.Log.Trace?.Log($"UDSStrafeSequence::Incoming");
                        break;
                    }
                case SequenceState.Strafing:
                    ClearCamera();
                    AudioEventManager.PlayRandomPilotVO(VOEvents.AirstrikeLaunched_Ally, base.Combat.LocalPlayerTeam, base.Combat.LocalPlayerTeam.units);
                    Mod.Log.Trace?.Log($"UDSStrafeSequence::Strafing");
                    break;
                case SequenceState.Finished:
                    {
                        UDSFlyAwaySequence sequence = new(Attacker, Velocity, 150f);
                        base.Combat.MessageCenter.PublishMessage(new AddParallelSequenceToStackMessage(sequence));
                        Mod.Log.Trace?.Log($"UDSStrafeSequence::Finished");
                        break;
                    }
            }
        }

        private void Update()
        {
            timeInCurrentState += Time.deltaTime;
            switch (state)
            {
                case SequenceState.Incoming:
                    if (Vector3.Distance(Attacker.CurrentPosition, StartPos) < MinWeaponRange)
                    {
                        SetState(SequenceState.Strafing);
                    }
                    break;
                case SequenceState.Strafing:
                    if (Vector3.Distance(Attacker.CurrentPosition, EndPos) < MinWeaponRange)
                    {
                        SetState(SequenceState.Finished);
                    }
                    break;
            }

            switch (state)
            {
                case SequenceState.Incoming:
                    SetPosition(Attacker.CurrentPosition + Velocity * Time.deltaTime, Attacker.CurrentRotation);
                    break;
                case SequenceState.Strafing:
                    SetPosition(Attacker.CurrentPosition + Velocity * Time.deltaTime, Attacker.CurrentRotation);
                    AttackNextTarget();
                    break;
                case SequenceState.Finished:
                    break;
            }
        }

        private void SetPosition(Vector3 position, Quaternion rotation)
        {
            Attacker.GameRep.thisTransform.position = position;
            Attacker.GameRep.thisTransform.rotation = rotation;
            Attacker.OnPositionUpdate(position, rotation, base.SequenceGUID, updateDesignMask: false, null, skipAbilityLogging: true);
        }

        private void CalcTargets()
        {
            AllTargets = [];
            List<AbstractActor> allActors = base.Combat.AllActors;
            for (int i = 0; i < allActors.Count; i++)
            {
                if (IsTarget(allActors[i]))
                {
                    AllTargets.Add(allActors[i]);
                }
            }
            Vector3 preStartPos = EndPos - StartPos * 2f;
            AllTargets.Sort(
                (AbstractActor x, AbstractActor y) => Vector3.Distance(y.CurrentPosition, preStartPos).CompareTo(Vector3.Distance(x.CurrentPosition, preStartPos)));
            Mod.Log.Debug?.Log("UDSStrafeSequence::CalcTargets - targets for attack are:");
            foreach (AbstractActor actor in AllTargets)
            {
                Mod.Log.Debug?.Log($" -- { actor.DistinctId()}");
            }
        }

        private bool IsTarget(AbstractActor actor)
        {
            Vector3 currentPosition = actor.CurrentPosition;
            Vector3 vector = NvMath.NearestPointStrict(StartPos, EndPos, currentPosition);
            vector.y = base.Combat.MapMetaData.GetLerpedHeightAt(vector);
            return Vector3.Distance(vector, currentPosition) < Radius;
        }

        private void GetWeaponsForStrafe()
        {

            StrafeWeapons = [];
            Mod.Log.Debug?.Log("UDSStrafeSequence::GetWeaponsForStrafe - Validating attacker weapons for strafe.");
            foreach (Weapon weapon in Attacker.Weapons)
            {
                Mod.Log.Debug?.Log($" -- Weapon: {weapon.Name} has weaponCategory.ID: {weapon.WeaponCategoryValue.ID}");
                if (Mod.Config.StrafeAllowedWeaponCategoryIDs.Contains(weapon.WeaponCategoryValue.ID))
                {
                    Mod.Log.Debug?.Log($" -- WeaponCategoryID matched a configured value, adding.");
                    StrafeWeapons.Add(weapon);
                }
                else
                {
                    Mod.Log.Debug?.Log($" -- WeaponCategoryID did not match, skipping.");
                }
            }
                
            if (StrafeWeapons.Count == 0)
            {
                CombatGameState.gameInfoLogger.LogError("ERROR!! No weapons found for strafing run.");
                return;
            }
            StrafeWeapons.Sort((Weapon x, Weapon y) => y.MaxRange.CompareTo(x.MaxRange));
            Mod.Log.Debug?.Log($"UDSStrafeSequence::GetWeaponsForStrafe - Sorted weapons for attack are: ");
            foreach (Weapon strafeWeapon in StrafeWeapons)
            {
                Mod.Log.Debug?.Log($"  --- {strafeWeapon.Name}  minRange: {strafeWeapon.MinRange}  maxRange: {strafeWeapon.MaxRange}");
            }
        }

        private Vector3 CalcStartPos()
        {
            Vector3 result = StartPos - Velocity * 6f;
            MinWeaponRange = StrafeWeapons[0].MaxRange;
            HeightOffset = MinWeaponRange / 4f;
            result.y += HeightOffset;
            return result;
        }

        private void AttackNextTarget()
        {
            timeSinceLastAttack += Time.deltaTime;
            if (!(timeSinceLastAttack > 0.35f) || base.Combat.AttackDirector.IsAnyAttackSequenceActive)
            {
                return;
            }

            if (AllTargets.Count <= 0) return; // Nothing to do

            AbstractActor nextTarget = AllTargets[0];

            while (!(Vector3.Distance(Attacker.CurrentPosition, nextTarget.CurrentPosition) > MinWeaponRange * 0.95f))
            {
                
                Mod.Log.Info?.Log($"UDSStrafeSequence::AttackNextTarget - attacker: {Attacker.DisplayName} resolving strafe attack against target: {nextTarget.DisplayName}");
                if (!Attacker.HasLOFToTargetUnit(nextTarget, StrafeWeapons[0]))
                {
                    AllTargets.RemoveAt(0);
                    Mod.Log.Info?.Log($"  No LOF, skipping");
                    continue;
                }

                CombatGameState.gameInfoLogger.LogWarning("attacking");
                AttackDirector attackDirector = base.Combat.AttackDirector;
                AttackDirector.AttackSequence attackSequence = 
                    attackDirector.CreateAttackSequence(base.SequenceGUID, Attacker, nextTarget, Attacker.CurrentPosition, Attacker.CurrentRotation, AllTargets.Count, StrafeWeapons, MeleeAttackType.NotSet, 0, isMoraleAttack: false);

                attackSequence.ResetWeapons();
                foreach (Weapon weapon in StrafeWeapons)
                {
                    weapon.PreFireWeapon(base.SequenceGUID);
                }

                attackDirector.PerformAttack(attackSequence);
                AllTargets.RemoveAt(0);
                timeSinceLastAttack = 0f;
                break;
            }
        }

        public override void OnAdded()
        {
            base.OnAdded();
            SetState(SequenceState.Incoming);
        }

        public override void OnUpdate()
        {
            base.OnUpdate();
            Update();
        }

        public override int Size()
        {
            return 0;
        }

        public override bool ShouldSave()
        {
            return false;
        }

        public override void Save(SerializationStream stream)
        {
        }

        public override void Load(SerializationStream stream)
        {
        }

        public override void LoadComplete()
        {
        }
    }
}
