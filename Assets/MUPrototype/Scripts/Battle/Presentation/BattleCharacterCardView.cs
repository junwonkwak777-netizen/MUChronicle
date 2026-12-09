using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class BattleCharacterCardView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] Image portrait, frame, hpFill, passiveIcon; [SerializeField] TMP_Text levelClassText, nameText, hpText, passiveName, passiveDescription, damageText;
        [SerializeField] Button[] skillButtons; [SerializeField] Image[] skillIcons, cooldownMasks; [SerializeField] TMP_Text[] cooldownTexts; [SerializeField] GameObject selectionGlow, currentTurnLabel;
        [SerializeField] CanvasGroup contentGroup; bool selected,casterDimmed; float selectionBlend,previousHp=-1,targetHp=-1,targetMaxHp=-1;
        Tween hpTween;
        bool[] skillHighlighted;
        Color[] skillBaseColors;
        string id; public string CharacterId => id; public event Action<string> Clicked; public event Action<string, int> SkillClicked; public event Action<string> PassiveTooltipRequested;
        public float HpNormalized => hpFill ? hpFill.rectTransform.anchorMax.x : 0f;
        void Awake() { skillHighlighted=new bool[skillButtons?.Length??0];skillBaseColors=new Color[skillButtons?.Length??0];if(damageText)damageText.gameObject.SetActive(false);for (int i = 0; i < skillButtons.Length; i++) { int index = i; if (skillButtons[i]) {skillButtons[i].onClick.AddListener(() => SkillClicked?.Invoke(id, index));var image=skillButtons[i].GetComponent<Image>();skillBaseColors[i]=image?image.color:Color.white;} } if (passiveIcon) { var trigger = passiveIcon.gameObject.GetComponent<EventTrigger>() ?? passiveIcon.gameObject.AddComponent<EventTrigger>(); var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter }; entry.callback.AddListener(_ => PassiveTooltipRequested?.Invoke(id)); trigger.triggers.Add(entry); } }
        public void SetData(CharacterBattleUIData data) { id = data.CharacterId; if (portrait && data.Portrait) portrait.sprite = data.Portrait; if (nameText) nameText.text = data.DisplayName; if (levelClassText) levelClassText.text = $"LV. {data.Level}  /  {data.ClassName}"; SetHP(data.CurrentHP, data.MaxHP); SetPassive(data.PassiveSkill); for (int i = 0; i < skillButtons.Length; i++) SetSkill(i, i < data.ActiveSkills.Count ? data.ActiveSkills[i] : null); }
        public void SetHP(float current, float max)
        {
            current=Mathf.Clamp(current,0,Mathf.Max(0,max));float value=max<=0?0:Mathf.Clamp01(current/(float)max);
            if(targetHp>=0&&Mathf.Approximately(current,targetHp)&&Mathf.Approximately(max,targetMaxHp))return;
            float startHp=previousHp<0?current:hpFill?Mathf.Clamp(hpFill.fillAmount*max,0,max):Mathf.Clamp(previousHp,0,max);
            targetHp=current;targetMaxHp=max;previousHp=current;
            hpTween?.Kill();
            if(!hpFill||startHp==current)
            {
                SetHorizontalFill(hpFill,value);
                if(hpText)hpText.text=$"{Mathf.CeilToInt(current):N0} / {Mathf.CeilToInt(max):N0}";
                return;
            }
            float displayedHp=startHp;
            hpTween=DOTween.To(()=>displayedHp,x=>
            {
                displayedHp=x;
                SetHorizontalFill(hpFill,max<=0?0:Mathf.Clamp01(x/max));
                if(hpText)hpText.text=$"{Mathf.CeilToInt(x):N0} / {Mathf.CeilToInt(max):N0}";
            },current,.45f).SetEase(current<startHp?Ease.OutCubic:Ease.OutQuad).SetUpdate(true)
                .OnComplete(()=>{SetHorizontalFill(hpFill,value);if(hpText)hpText.text=$"{Mathf.CeilToInt(current):N0} / {Mathf.CeilToInt(max):N0}";hpTween=null;});
        }
        static void SetHorizontalFill(Image image,float normalized)
        {
            if(!image)return;
            normalized=Mathf.Clamp01(normalized);image.fillAmount=normalized;
            var rect=image.rectTransform;var min=rect.anchorMin;var max=rect.anchorMax;
            min.x=0f;max.x=normalized;rect.anchorMin=min;rect.anchorMax=max;
            var offsetMin=rect.offsetMin;var offsetMax=rect.offsetMax;
            offsetMin.x=0f;offsetMax.x=0f;rect.offsetMin=offsetMin;rect.offsetMax=offsetMax;
        }
        void OnDestroy(){hpTween?.Kill();}
        public void SetSelected(bool value) { selected = value; if (selectionGlow) selectionGlow.SetActive(value); if (currentTurnLabel) currentTurnLabel.SetActive(value); if (frame) frame.color = value ? new Color(1f, .74f, .2f) : new Color(.35f, .27f, .15f); }
        public void SetCasterFocus(bool isCaster,bool anotherCasterActive)
        {
            SetSelected(isCaster);
            casterDimmed=anotherCasterActive&&!isCaster;
        }
        public void SetActionState(bool incapacitated,bool acted,bool available)
        {
            string text=incapacitated?"행동 불능":acted?"행동 완료":available?"사용 가능":"입력 잠금";
            if(currentTurnLabel){currentTurnLabel.SetActive(incapacitated||acted||selected);var label=currentTurnLabel.GetComponentInChildren<TMP_Text>();if(label)label.text=text;}
            if(contentGroup)contentGroup.alpha=incapacitated?.4f:acted?.55f:1f;
            if(!available)SetInputEnabled(false);
        }
        void Update() { selectionBlend = Mathf.MoveTowards(selectionBlend, selected ? 1f : 0f, Time.unscaledDeltaTime / .2f); transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.04f, selectionBlend); if (contentGroup) contentGroup.alpha = casterDimmed?.48f:Mathf.Lerp(.82f, 1f, selectionBlend);for(int i=0;i<skillHighlighted.Length;i++)if(skillHighlighted[i]&&skillButtons[i]){var image=skillButtons[i].GetComponent<Image>();if(image)image.color=Color.Lerp(skillBaseColors[i],new Color(1f,.72f,.18f),.45f+.45f*Mathf.Sin(Time.unscaledTime*6f));skillButtons[i].transform.localScale=Vector3.one*(1f+.045f*Mathf.Sin(Time.unscaledTime*6f));} }
        public void SetInputEnabled(bool value) { for (int i = 0; i < skillButtons.Length; i++) if (skillButtons[i]) skillButtons[i].interactable = value; }
        public void SetSkill(int index, SkillBattleUIData data) { if (index < 0 || index >= skillButtons.Length || !skillButtons[index]) return; skillButtons[index].gameObject.SetActive(data != null); if (data == null) return;if(skillHighlighted==null||skillHighlighted.Length!=skillButtons.Length)skillHighlighted=new bool[skillButtons.Length];skillHighlighted[index]=data.IsHighlighted;if(!data.IsHighlighted){var image=skillButtons[index].GetComponent<Image>();if(image)image.color=skillBaseColors!=null&&index<skillBaseColors.Length?skillBaseColors[index]:Color.white;skillButtons[index].transform.localScale=Vector3.one;} if (index < skillIcons.Length && skillIcons[index] && data.Icon) skillIcons[index].sprite = data.Icon; SetCooldown(index, data.RemainingTurns, data.MaxTurns); skillButtons[index].interactable = data.IsAvailable && data.RemainingTurns <= 0; }
        public void SetCooldown(int index, int remaining, int max) { if (index < cooldownMasks.Length && cooldownMasks[index]) { cooldownMasks[index].gameObject.SetActive(remaining > 0); cooldownMasks[index].fillAmount = max <= 0 ? 0 : Mathf.Clamp01((float)remaining / max); } if (index < cooldownTexts.Length && cooldownTexts[index]) cooldownTexts[index].text = remaining > 0 ? remaining.ToString() : ""; }
        public void SetPassive(PassiveBattleUIData data) { if (passiveIcon && data?.Icon) passiveIcon.sprite = data.Icon; if (passiveName) passiveName.text = data?.DisplayName ?? ""; if (passiveDescription) passiveDescription.text = data?.Description ?? ""; }
        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(id);
    }
}
