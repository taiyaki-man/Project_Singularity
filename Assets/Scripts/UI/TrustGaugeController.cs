using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ProjectSingularity.Dialogues;

namespace ProjectSingularity.Dialogues.UI
{
    public class TrustGaugeController : MonoBehaviour
    {
        [Header("Director")]
        [SerializeField] private DialogueDirector director;

        [Header("UI")]
        [SerializeField] private Image fillImage;      // GaugeFill
        [SerializeField] private TMP_Text valueText;   // TrustValueText

        [Header("Options")]
        [SerializeField] private int maxTrust = 100;

        private InvestigationStateSO state;

        private void Awake()
        {
            if (director != null) state = director.RuntimeInvestigationState;
        }

        private void Update()
        {
            if (state == null) return;

            int trust = Mathf.Clamp(state.trust, 0, maxTrust);

            if (fillImage != null)
                fillImage.fillAmount = maxTrust <= 0 ? 0f : (trust / (float)maxTrust);

            if (valueText != null)
                valueText.text = $"Trust {trust}/{maxTrust}";
        }
    }
}
