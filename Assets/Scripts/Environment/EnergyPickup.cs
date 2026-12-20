using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Optional golden energy pickup placed along side lanes (Assignment #2 mechanic).
    /// Collecting it with any friendly guardian awards bonus run Energy and plays feedback.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class EnergyPickup : MonoBehaviour
    {
        [SerializeField] private int energyAmount = 10;
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FeedbackManager feedbackManager;
        [SerializeField] private TMP_Text labelText;

        private bool _collected;
        private Transform _visualSpin;
        private float _bobPhase;
        private Vector3 _baseVisualPos;

        public void Configure(
            int amount,
            GameManager gm,
            FeedbackManager fb,
            TMP_Text label,
            Transform spinVisual = null)
        {
            energyAmount = Mathf.Max(1, amount);
            gameManager = gm;
            feedbackManager = fb;
            labelText = label;
            _visualSpin = spinVisual;
            _collected = false;
            _bobPhase = (transform.position.x + transform.position.z) * 0.7f;
            if (_visualSpin != null)
            {
                _baseVisualPos = _visualSpin.localPosition;
            }

            if (labelText != null)
            {
                labelText.text = $"+{energyAmount}";
            }
        }

        private void Update()
        {
            if (_collected || _visualSpin == null) return;
            _visualSpin.Rotate(0f, 95f * Time.deltaTime, 0f, Space.Self);
            _bobPhase += Time.deltaTime * 3.2f;
            _visualSpin.localPosition = _baseVisualPos + Vector3.up * (Mathf.Sin(_bobPhase) * 0.08f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected || gameManager == null || !gameManager.IsPlaying)
            {
                return;
            }

            if (!other.TryGetComponent<UnitAgent>(out var unit) || unit.UnitTeam != UnitAgent.Team.Friendly || unit.IsConsumed)
            {
                return;
            }

            _collected = true;
            gameManager.AddRunBonusEnergy(energyAmount);
            feedbackManager?.OnGateTriggered(transform.position + Vector3.up * 0.9f, $"+{energyAmount} ENERGY!");
            feedbackManager?.PlayUiClick();
            gameObject.SetActive(false);
        }
    }
}
