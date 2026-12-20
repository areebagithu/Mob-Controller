using System.Collections.Generic;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Modular Enemy AI controller supporting:
    /// 1) Designated area patrolling, 2) Nearby target detection, 3) Pursuing targets,
    /// 4) Combat-range attacks with invalid-target disengagement, and
    /// 5) Enemy Commander squad leadership & follower formations.
    /// </summary>
    public class EnemyAIController : MonoBehaviour
    {
        public enum AIState
        {
            MarchLane,
            Patrol,
            FollowCommander,
            PursueTarget,
            AttackTarget
        }

        [Header("AI Tuning")]
        [SerializeField] private float detectionRange = 6.2f;
        [SerializeField] private float disengageRange = 8.2f;
        [SerializeField] private float patrolSpeedFactor = 0.72f;
        [SerializeField] private bool isCommander;

        private AIState _state = AIState.MarchLane;
        private Vector3 _patrolCenter;
        private float _patrolHalfWidth = 2.6f;
        private float _patrolZOffset = 0.6f;
        private int _patrolWaypointIndex;

        private EnemyAIController _commander;
        private Vector3 _commanderOffset;
        private readonly List<EnemyAIController> _followers = new List<EnemyAIController>(8);

        public AIState CurrentState => _state;
        public bool IsCommander => isCommander;
        public bool HasPatrolZone => _hasPatrolZone;
        private bool _hasPatrolZone;

        public void ResetAI()
        {
            _state = AIState.MarchLane;
            _hasPatrolZone = false;
            isCommander = false;
            _commander = null;
            _commanderOffset = Vector3.zero;
            _followers.Clear();
            _patrolWaypointIndex = 0;
        }

        public void ConfigureAsPatrol(Vector3 center, float halfWidth = 2.6f, float zSpan = 0.7f)
        {
            _hasPatrolZone = true;
            _patrolCenter = center;
            _patrolHalfWidth = Mathf.Max(0.8f, halfWidth);
            _patrolZOffset = zSpan;
            _patrolWaypointIndex = 0;
            _state = AIState.Patrol;
        }

        public void ConfigureAsCommander(bool commanderFlag)
        {
            isCommander = commanderFlag;
        }

        public void AssignToCommander(EnemyAIController commander, Vector3 formationOffset)
        {
            _commander = commander;
            _commanderOffset = formationOffset;
            if (commander != null && commander != this)
            {
                commander.RegisterFollower(this);
                _state = AIState.FollowCommander;
            }
        }

        public void RegisterFollower(EnemyAIController follower)
        {
            if (follower != null && !_followers.Contains(follower))
            {
                _followers.Add(follower);
            }
        }

        public UnitAgent GetCommanderPrimaryTarget()
        {
            if (_commander == null || !_commander.gameObject.activeInHierarchy) return null;
            if (_commander.TryGetComponent<UnitAgent>(out var cmdAgent) && !cmdAgent.IsConsumed && !cmdAgent.IsDying)
            {
                return cmdAgent.CurrentTarget;
            }
            return null;
        }

        public float GetEffectiveSpeedMultiplier(float baseSlow)
        {
            float aura = (_commander != null && _commander.gameObject.activeInHierarchy) ? 1.15f : 1f;
            float modeFactor = _state == AIState.Patrol ? patrolSpeedFactor : 1f;
            return baseSlow * aura * modeFactor;
        }

        public Vector3 ComputeMoveVelocity(UnitAgent self, float effectiveSpeed, float attackRange, float laneLimit)
        {
            Vector3 pos = self.CachedPosition;
            UnitAgent target = self.CurrentTarget;

            // Validate current target; disengage cleanly if defeated/invalid/out of range
            if (target != null && !CombatCoordinator.IsTargetValid(self, target, disengageRange * disengageRange))
            {
                self.ClearTarget();
                target = null;
            }

            // Inherit commander target if follower has no direct target
            if (target == null && _commander != null)
            {
                UnitAgent cmdTarget = GetCommanderPrimaryTarget();
                if (CombatCoordinator.IsTargetValid(self, cmdTarget, disengageRange * disengageRange))
                {
                    self.AssignTarget(cmdTarget);
                    target = cmdTarget;
                }
            }

            if (target != null)
            {
                Vector3 toTarget = target.CachedPosition - pos;
                toTarget.y = 0f;
                float dist = toTarget.magnitude;

                if (dist <= attackRange)
                {
                    _state = AIState.AttackTarget;
                    return Vector3.zero;
                }

                _state = AIState.PursueTarget;
                Vector3 dir = dist > 0.01f ? (toTarget / dist) : Vector3.back;
                return dir * effectiveSpeed;
            }

            // No target: Follow Commander if assigned and commander alive
            if (_commander != null && _commander.gameObject.activeInHierarchy && _commander.TryGetComponent<UnitAgent>(out var cmd) && !cmd.IsConsumed && !cmd.IsDying)
            {
                _state = AIState.FollowCommander;
                Vector3 desiredSlot = cmd.CachedPosition + _commanderOffset;
                if (!_commander.HasPatrolZone && Mathf.Abs(cmd.CachedPosition.x) <= laneLimit + 0.5f)
                {
                    desiredSlot.x = Mathf.Clamp(desiredSlot.x, -laneLimit + 0.35f, laneLimit - 0.35f);
                }
                Vector3 toSlot = desiredSlot - pos;
                toSlot.y = 0f;
                float slotDist = toSlot.magnitude;
                if (slotDist < 0.28f) return _commander.HasPatrolZone ? Vector3.zero : Vector3.back * (effectiveSpeed * 0.85f);
                return toSlot.normalized * effectiveSpeed;
            }

            // No target & no active commander: Patrol designated zone or March down lane
            if (_hasPatrolZone)
            {
                _state = AIState.Patrol;
                Vector3 wp = GetCurrentPatrolWaypoint();
                Vector3 toWp = wp - pos;
                toWp.y = 0f;
                if (toWp.magnitude < 0.45f)
                {
                    _patrolWaypointIndex = (_patrolWaypointIndex + 1) % 3;
                    wp = GetCurrentPatrolWaypoint();
                    toWp = wp - pos;
                    toWp.y = 0f;
                }
                return toWp.sqrMagnitude > 0.001f ? toWp.normalized * effectiveSpeed : Vector3.zero;
            }

            _state = AIState.MarchLane;
            float xCorrection = 0f;
            if (pos.x > laneLimit) xCorrection = -6f;
            else if (pos.x < -laneLimit) xCorrection = 6f;
            return new Vector3(xCorrection, 0f, -effectiveSpeed);
        }

        private Vector3 GetCurrentPatrolWaypoint()
        {
            return _patrolWaypointIndex switch
            {
                0 => _patrolCenter + new Vector3(-_patrolHalfWidth, 0f, 0f),
                1 => _patrolCenter + new Vector3(_patrolHalfWidth, 0f, _patrolZOffset),
                _ => _patrolCenter + new Vector3(0f, 0f, -_patrolZOffset)
            };
        }

        public float DetectionRange => detectionRange;
    }
}
