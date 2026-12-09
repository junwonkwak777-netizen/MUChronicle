using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class BossStatusView : MonoBehaviour
    {
        [SerializeField] Image portrait, hpFill, delayedFill, hitFlash;
        [SerializeField] TMP_Text bossName, hpText, percentText, phaseText, defeatedText, damageText;
        [SerializeField] float hpAnimationDuration = .28f;
        float shown = 1, delayed = 1, target = 1, maxHp = 1, previousHp = -1, flashUntil, damageUntil;
        public float ShownNormalized => shown;
        public float TargetNormalized => target;
        public void SetBossData(BossBattleUIData data) { if (data == null) return; SetBossName(data.DisplayName); SetBossPortrait(data.Portrait); SetBossPhase(data.CurrentPhase); SetBossHP(data.CurrentHP, data.MaxHP, true); SetBossDefeated(data.IsDefeated); }
        public void SetBossName(string value) { if (bossName) bossName.text = value; }
        public void SetBossPortrait(Sprite value) { if (portrait && value) portrait.sprite = value; }
        public void SetBossPhase(int value) { if (phaseText) phaseText.text = value > 0 ? $"PHASE {value}" : ""; }
        public void SetBossDefeated(bool value) { if (defeatedText) defeatedText.gameObject.SetActive(value); }
        public void SetBossHP(float current, float maximum, bool animate)
        {
            maximum = Mathf.Max(1, maximum); current = Mathf.Clamp(current, 0, maximum); maxHp = maximum; target = current / maximum;
            if (previousHp >= 0 && current < previousHp) flashUntil = Time.unscaledTime + .18f;
            previousHp = current; if (!animate) shown = delayed = target; if (hpText) hpText.text = $"{Mathf.CeilToInt(current):N0} / {Mathf.CeilToInt(maximum):N0}"; if (percentText) percentText.text = $"{Mathf.RoundToInt(target*100)}%";
        }
        void Update()
        {
            float speed = hpAnimationDuration <= 0 ? 100 : 1f / hpAnimationDuration; shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * speed); delayed = Mathf.MoveTowards(delayed, target, Time.unscaledDeltaTime * speed * .45f);
            SetHorizontalFill(hpFill,shown);SetHorizontalFill(delayedFill,delayed);if (hitFlash) hitFlash.color = new Color(1f, .15f, .1f, Time.unscaledTime < flashUntil ? .45f : 0);
            if (damageText && damageText.gameObject.activeSelf) damageText.gameObject.SetActive(false);
        }
        static void SetHorizontalFill(Image image,float normalized)
        {
            if(!image)return;normalized=Mathf.Clamp01(normalized);image.fillAmount=1f;
            var rect=image.rectTransform;var min=rect.anchorMin;var max=rect.anchorMax;
            min.x=0;max.x=normalized;rect.anchorMin=min;rect.anchorMax=max;
            var offsetMin=rect.offsetMin;var offsetMax=rect.offsetMax;offsetMin.x=0;offsetMax.x=0;rect.offsetMin=offsetMin;rect.offsetMax=offsetMax;
        }
    }
}
