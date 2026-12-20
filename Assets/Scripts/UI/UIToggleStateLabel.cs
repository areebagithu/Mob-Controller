using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSwarm
{
    /// <summary>
    /// Synchronizes an ON/OFF badge label inside a Settings Toggle automatically.
    /// </summary>
    [RequireComponent(typeof(Toggle))]
    public class UIToggleStateLabel : MonoBehaviour
    {
        [SerializeField] private TMP_Text stateText;
        private Toggle _toggle;

        private void Awake()
        {
            _toggle = GetComponent<Toggle>();
            if (stateText == null) stateText = GetComponentInChildren<TMP_Text>(true);
            if (_toggle != null) _toggle.onValueChanged.AddListener(UpdateLabel);
        }

        private void OnEnable()
        {
            if (_toggle != null) UpdateLabel(_toggle.isOn);
        }

        private void UpdateLabel(bool isOn)
        {
            if (stateText != null) stateText.text = isOn ? "ON" : "OFF";
        }
    }
}
