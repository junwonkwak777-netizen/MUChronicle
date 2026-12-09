using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class SupportSlotView : MonoBehaviour
    {
        [SerializeField] Button button; [SerializeField] Image portrait, skillIcon, cooldownMask; [SerializeField] TMP_Text title, cooldownText; public event Action Clicked;
        void Awake() { if (button) button.onClick.AddListener(() => Clicked?.Invoke()); }
        public void SetData(SupportBattleUIData data) { if (title) title.text = data?.DisplayName ?? "서포트"; if (portrait && data?.Portrait) portrait.sprite = data.Portrait; if (skillIcon && data?.SkillIcon) skillIcon.sprite = data.SkillIcon; if (cooldownText) cooldownText.text = data?.CooldownText ?? ""; }
        public void SetAvailable(bool value) { if (button) button.interactable = value; if (cooldownMask) cooldownMask.gameObject.SetActive(!value); }
    }
}
