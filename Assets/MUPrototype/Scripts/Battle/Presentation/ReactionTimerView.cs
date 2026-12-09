using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class ReactionTimerView : MonoBehaviour
    {
        [SerializeField] Image radialFill; [SerializeField] TMP_Text remainingText; [SerializeField] CanvasGroup pulseGroup;
        public void SetTimer(float normalized, float seconds) { normalized = Mathf.Clamp01(normalized); if (radialFill) { radialFill.fillAmount = normalized; radialFill.color = normalized <= .3f ? new Color(1f, .2f, .15f) : new Color(1f, .76f, .15f); } if (remainingText) remainingText.text = $"{seconds:0.0}"; if (pulseGroup) pulseGroup.alpha = normalized <= .3f ? .55f + Mathf.PingPong(Time.unscaledTime * 5f, .45f) : 1f; }
    }
}
