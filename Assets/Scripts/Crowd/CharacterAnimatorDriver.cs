using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Drives a Humanoid Animator (Idle, Walk, Run, CombatIdle, Attack, Hit, Death) when a rigged
    /// character model & AnimationClips are attached, while degrading safely when clips are not yet imported.
    /// </summary>
    public class CharacterAnimatorDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int CombatModeHash = Animator.StringToHash("CombatMode");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int HitHash = Animator.StringToHash("Hit");
        private static readonly int DieHash = Animator.StringToHash("Die");

        public bool HasValidHumanoidRig => animator != null && animator.runtimeAnimatorController != null && animator.avatar != null && animator.avatar.isValid;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>(true);
            }
        }

        public void SetAnimator(Animator target)
        {
            animator = target;
        }

        public void UpdateLocomotion(float worldSpeed, bool inCombatRange)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;

            animator.SetFloat(SpeedHash, worldSpeed);
            animator.SetBool(IsMovingHash, worldSpeed > 0.15f);
            animator.SetBool(CombatModeHash, inCombatRange);
        }

        public void TriggerAttack()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetTrigger(AttackHash);
        }

        public void TriggerHit()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetTrigger(HitHash);
        }

        public void TriggerDeath()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.SetTrigger(DieHash);
        }

        public void ResetForPool()
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;
            animator.Rebind();
            animator.Update(0f);
        }
    }
}
