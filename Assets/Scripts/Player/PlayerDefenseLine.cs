using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Detects enemy polluters breaching the player's cannon line and reduces Player Base HP.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PlayerDefenseLine : MonoBehaviour
    {
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FeedbackManager feedbackManager;

        private void OnTriggerEnter(Collider other)
        {
            if (gameManager == null || !gameManager.IsPlaying || config == null)
            {
                return;
            }

            if (!other.TryGetComponent<UnitAgent>(out var unit))
            {
                return;
            }

            if (unit.UnitTeam != UnitAgent.Team.Enemy || unit.IsConsumed)
            {
                return;
            }

            Vector3 hitPos = unit.transform.position + Vector3.up * 0.8f;
            unit.Consume();

            int dmg = Mathf.Max(1, config.enemyDamageToPlayer);
            feedbackManager?.OnPlayerDefenseHit(hitPos, dmg);
            gameManager.DamagePlayerBase(dmg);
        }
    }
}
