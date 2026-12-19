using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Bridges ThirdPersonController locomotion (Idle, Walk, Run, Jump, Fall, Land) into the
    /// Animator Controller (AC_ThirdPersonHero) and drives articulated procedural limb pivots
    /// until external Humanoid AnimationClips are imported into the Animator states.
    /// </summary>
    public class ThirdPersonAnimatorBridge : MonoBehaviour
    {
        [Header("Animator & Rig Roots")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform hipsRoot;
        [SerializeField] private Transform torsoPivot;
        [SerializeField] private Transform armLeftPivot;
        [SerializeField] private Transform armRightPivot;
        [SerializeField] private Transform legLeftPivot;
        [SerializeField] private Transform legRightPivot;
        [SerializeField] private bool useProceduralLimbFallback = true;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int VerticalVelHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int IsSprintingHash = Animator.StringToHash("IsSprinting");
        private static readonly int JumpHash = Animator.StringToHash("Jump");
        private static readonly int LandHash = Animator.StringToHash("Land");

        private Vector3 _defaultHipsPos;
        private float _cycle;
        private float _landImpactTimer;
        private bool _cachedHips;

        public void BindParts(Animator anim, Transform hips, Transform torso, Transform armL, Transform armR, Transform legL, Transform legR)
        {
            animator = anim;
            hipsRoot = hips;
            torsoPivot = torso;
            armLeftPivot = armL;
            armRightPivot = armR;
            legLeftPivot = legL;
            legRightPivot = legR;
            CacheHips();
        }

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            CacheHips();
        }

        private void CacheHips()
        {
            if (_cachedHips || hipsRoot == null) return;
            _cachedHips = true;
            _defaultHipsPos = hipsRoot.localPosition;
        }

        public void TriggerJump()
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger(JumpHash);
            }
        }

        public void TriggerLand(float impactSpeed)
        {
            _landImpactTimer = Mathf.Clamp(Mathf.Abs(impactSpeed) * 0.02f, 0.08f, 0.22f);
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger(LandHash);
            }
        }

        public void UpdateStates(float horizontalSpeed, float verticalVelocity, bool isGrounded, bool isSprinting)
        {
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat(SpeedHash, horizontalSpeed);
                animator.SetBool(IsGroundedHash, isGrounded);
                animator.SetFloat(VerticalVelHash, verticalVelocity);
                animator.SetBool(IsSprintingHash, isSprinting);
            }

            if (useProceduralLimbFallback && (!HasValidAvatarWithClips()))
            {
                AnimateArticulatedRig(horizontalSpeed, verticalVelocity, isGrounded, isSprinting);
            }
        }

        private bool HasValidAvatarWithClips()
        {
            if (animator == null || animator.avatar == null || !animator.avatar.isValid || animator.runtimeAnimatorController == null)
                return false;
            return animator.GetCurrentAnimatorClipInfoCount(0) > 0;
        }

        private void AnimateArticulatedRig(float speed, float vertVel, bool grounded, bool sprinting)
        {
            if (hipsRoot == null) return;
            CacheHips();

            if (_landImpactTimer > 0f) _landImpactTimer -= Time.deltaTime;

            float dt = Time.deltaTime;
            float targetHipsY = _defaultHipsPos.y;
            float torsoTiltX = 0f;
            float armSwing = 0f;
            float legSwing = 0f;
            float armRaise = 0f;

            if (!grounded)
            {
                // Jump rising vs Falling brace
                if (vertVel > 0.5f)
                {
                    torsoTiltX = -6f;
                    armRaise = -35f;
                    legSwing = 26f;
                }
                else
                {
                    torsoTiltX = 10f;
                    armRaise = -55f;
                    legSwing = 16f;
                }
            }
            else if (speed > 0.25f)
            {
                float freq = sprinting ? 13.5f : 9.2f;
                _cycle += dt * freq;
                float swingAmp = sprinting ? 48f : 30f;
                armSwing = Mathf.Sin(_cycle) * swingAmp;
                legSwing = Mathf.Sin(_cycle) * (swingAmp * 0.95f);
                torsoTiltX = sprinting ? 14f : 6f;
                targetHipsY += Mathf.Abs(Mathf.Sin(_cycle)) * (sprinting ? 0.09f : 0.045f);
            }
            else
            {
                // Subtle Idle breathing
                _cycle += dt * 2.2f;
                targetHipsY += Mathf.Sin(_cycle) * 0.02f;
                armSwing = Mathf.Sin(_cycle) * 2.5f;
            }

            if (_landImpactTimer > 0f)
            {
                targetHipsY -= 0.14f * (_landImpactTimer / 0.20f);
                torsoTiltX += 12f;
            }

            hipsRoot.localPosition = Vector3.Lerp(hipsRoot.localPosition, new Vector3(_defaultHipsPos.x, targetHipsY, _defaultHipsPos.z), dt * 16f);
            if (torsoPivot != null)
            {
                torsoPivot.localRotation = Quaternion.Slerp(torsoPivot.localRotation, Quaternion.Euler(torsoTiltX, 0f, 0f), dt * 14f);
            }

            Quaternion targetArmL = grounded ? Quaternion.Euler(armSwing, 0f, 4f) : Quaternion.Euler(armRaise, 0f, 24f);
            Quaternion targetArmR = grounded ? Quaternion.Euler(-armSwing, 0f, -4f) : Quaternion.Euler(armRaise, 0f, -24f);
            Quaternion targetLegL = grounded ? Quaternion.Euler(-legSwing, 0f, 0f) : Quaternion.Euler(-legSwing, 0f, 0f);
            Quaternion targetLegR = grounded ? Quaternion.Euler(legSwing, 0f, 0f) : Quaternion.Euler(legSwing * 0.5f, 0f, 0f);

            float limbSpeed = dt * 16f;
            if (armLeftPivot != null) armLeftPivot.localRotation = Quaternion.Slerp(armLeftPivot.localRotation, targetArmL, limbSpeed);
            if (armRightPivot != null) armRightPivot.localRotation = Quaternion.Slerp(armRightPivot.localRotation, targetArmR, limbSpeed);
            if (legLeftPivot != null) legLeftPivot.localRotation = Quaternion.Slerp(legLeftPivot.localRotation, targetLegL, limbSpeed);
            if (legRightPivot != null) legRightPivot.localRotation = Quaternion.Slerp(legRightPivot.localRotation, targetLegR, limbSpeed);
        }
    }
}
