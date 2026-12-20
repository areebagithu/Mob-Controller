using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Drives the unit Animator Controller (Idle, Run, Jump, Punch, Jab, Hit, Defeat)
    /// and receives AnimationEvents from combat/defeat clips for synced UnitAgent execution.
    /// </summary>
    public class CharacterAnimatorDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private UnitAgent ownerUnit;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int CombatModeHash = Animator.StringToHash("CombatMode");
        private static readonly int AttackIndexHash = Animator.StringToHash("AttackIndex");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int JumpHash = Animator.StringToHash("Jump");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int DieHash = Animator.StringToHash("Die");

        private const float ReferenceRunSpeed = 6.5f;
        private int _nextAttackVariant;

        public bool IsControllerReady => animator != null && animator.runtimeAnimatorController != null;
        public bool HasValidHumanoidRig => IsControllerReady && animator.avatar != null && animator.avatar.isValid;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>();
                if (animator == null) animator = GetComponentInChildren<Animator>(true);
            }
            if (ownerUnit == null)
            {
                ownerUnit = GetComponentInParent<UnitAgent>();
            }
            if (animator != null)
            {
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
        }

        public void SetAnimator(Animator target)
        {
            animator = target;
        }

        public void UpdateLocomotion(float worldSpeed, bool inCombatRange)
        {
            if (!IsControllerReady) return;

            animator.SetFloat(SpeedHash, worldSpeed);
            animator.SetBool(IsMovingHash, worldSpeed > 0.15f);
            animator.SetBool(CombatModeHash, inCombatRange);

            // Feet match the ground: slowed / heavy units visibly run slower, boosted units faster
            float targetPlayback = (!inCombatRange && worldSpeed > 0.15f)
                ? Mathf.Clamp(worldSpeed / ReferenceRunSpeed, 0.65f, 1.5f)
                : 1f;
            animator.speed = Mathf.MoveTowards(animator.speed, targetPlayback, Time.deltaTime * 4f);
        }

        public void TriggerJump()
        {
            if (!IsControllerReady) return;
            animator.SetTrigger(JumpHash);
        }

        public void TriggerAttack()
        {
            if (!IsControllerReady) return;
            animator.SetInteger(AttackIndexHash, _nextAttackVariant);
            _nextAttackVariant = Random.value < 0.5f ? 0 : 1; // Mix Punch (0) and Jab (1) so a crowd never swings in sync
            animator.SetTrigger(AttackHash);
        }

        public void TriggerHit()
        {
            if (!IsControllerReady) return;
            animator.SetTrigger(HitHash);
        }

        public void TriggerDeath()
        {
            if (!IsControllerReady) return;
            animator.ResetTrigger(AttackHash);
            animator.ResetTrigger(HitHash);
            animator.SetTrigger(DieHash);
        }

        public void ResetForPool()
        {
            if (!IsControllerReady) return;
            _nextAttackVariant = 0;
            animator.speed = 1f;
            animator.Rebind();
            animator.Update(0f);
        }

        // Called via AnimationEvent in Anim_Unit_Punch / Anim_Unit_Jab
        public void OnAnimationAttackHit()
        {
            ownerUnit?.HandleAnimationAttackImpact();
        }

        // Called via AnimationEvent in Anim_Unit_Defeat
        public void OnAnimationDefeatComplete()
        {
            ownerUnit?.HandleAnimationDefeatComplete();
        }
    }
}
