using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    [RequireComponent(typeof(Button))]
    public sealed class ChaosGaugeView : MonoBehaviour
    {
        public enum ChaosGaugeState { Empty, Charging, Ready, Locked, Executing, Disabled }
        [SerializeField] Image fill, glow; [SerializeField] TMP_Text valueText, gainText, readyText; [SerializeField] float animationSpeed = 3f;
        Button button; float target, shown, gainUntil; ChaosGaugeState state;
        public event System.Action Clicked;
        public ChaosGaugeState State => state;
        public float ShownNormalized => shown;
        public float TargetNormalized => target;
        public bool IsButtonInteractable => button && button.interactable;
        void Awake(){button=GetComponent<Button>();button.targetGraphic=GetComponent<Image>();button.onClick.AddListener(Click);}
        void OnDestroy(){if(button)button.onClick.RemoveListener(Click);}
        void Click(){if(state!=ChaosGaugeState.Ready)return;Debug.Log("[ChaosCombo] Button clicked.");Clicked?.Invoke();}
        public void SetState(ChaosGaugeState next){state=next;if(!button)button=GetComponent<Button>();button.enabled=true;button.interactable=next==ChaosGaugeState.Ready;if(readyText){readyText.gameObject.SetActive(next==ChaosGaugeState.Ready||next==ChaosGaugeState.Locked);readyText.text=next==ChaosGaugeState.Locked?"침식 · 합동기 잠금":"합동기 사용 가능";}}
        public void SetValue(float normalized) { float next = Mathf.Clamp01(normalized); if (next > target + .001f && gainText) { gainText.text = $"+{Mathf.RoundToInt((next - target) * 100f)}%"; gainText.gameObject.SetActive(true); gainUntil = Time.unscaledTime + .8f; } target = next; }
        public void SetSkillName(string value){if(readyText&&state==ChaosGaugeState.Ready)readyText.text=value;}
        public void ResetView()
        {
            target=shown=0;gainUntil=0;state=ChaosGaugeState.Empty;
            SetHorizontalFill(fill,0);if(valueText)valueText.text="0%";if(gainText){gainText.text="";gainText.gameObject.SetActive(false);}
            if(glow)glow.gameObject.SetActive(false);if(readyText){readyText.text="";readyText.gameObject.SetActive(false);}
            if(!button)button=GetComponent<Button>();if(button)button.interactable=false;
        }
        void Update() { shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * animationSpeed); SetHorizontalFill(fill,shown); if (valueText) valueText.text = $"{Mathf.RoundToInt(shown * 100f)}%"; bool ready = state==ChaosGaugeState.Ready; if (glow) { glow.gameObject.SetActive(ready); glow.color = new Color(1f, .7f, .15f, ready ? .45f + Mathf.PingPong(Time.unscaledTime * 1.6f, .45f) : 0); glow.transform.localScale=Vector3.one*(1f+(ready?Mathf.PingPong(Time.unscaledTime*.12f,.06f):0)); } if (gainText && gainText.gameObject.activeSelf && Time.unscaledTime >= gainUntil) gainText.gameObject.SetActive(false); }
        static void SetHorizontalFill(Image image,float normalized)
        {
            if(!image)return;
            normalized=Mathf.Clamp01(normalized);image.fillAmount=normalized;
            var rect=image.rectTransform;var min=rect.anchorMin;var max=rect.anchorMax;
            min.x=0f;max.x=normalized;rect.anchorMin=min;rect.anchorMax=max;
            var offsetMin=rect.offsetMin;var offsetMax=rect.offsetMax;
            offsetMin.x=0f;offsetMax.x=0f;rect.offsetMin=offsetMin;rect.offsetMax=offsetMax;
        }
    }
}
