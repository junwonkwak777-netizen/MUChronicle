using MUPrototype.Battle.Core;
using MUPrototype.Battle.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class SkillTimingView : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] CanvasGroup canvasGroup;
        [SerializeField] TMP_Text characterName,skillName,instructionText,timingCueText,resultText;
        [SerializeField] Image skillIcon;
        [SerializeField] RectTransform normalZone,successZone,perfectZone,impactLine,movingCursor,playerInputMarker;
        [SerializeField] Animator animator;
        PartyBattleController battle;
        bool submitted; SkillActiveCommandData command;
        public bool IsVisible=>gameObject.activeSelf;
        public string DisplayedSkillName=>skillName?skillName.text:"";
        public bool InputMarkerVisible=>playerInputMarker&&playerInputMarker.gameObject.activeSelf;
        public bool CursorVisible=>movingCursor&&movingCursor.gameObject.activeInHierarchy;
        public float CursorX=>movingCursor?movingCursor.anchorMin.x:0;

        public void Bind(PartyBattleController controller){battle=controller;}
        public void Show(string actor,string name,Sprite icon,SkillActiveCommandData data)
        {
            command=data;submitted=false;gameObject.SetActive(true);if(canvasGroup){canvasGroup.alpha=1;canvasGroup.interactable=true;canvasGroup.blocksRaycasts=true;}
            if(characterName)characterName.text=$"{actor}의 스킬";if(skillName)skillName.text=name;if(skillIcon){skillIcon.gameObject.SetActive(icon);if(icon)skillIcon.sprite=icon;}
            if(instructionText)instructionText.text=data.InstructionText;if(timingCueText)timingCueText.text=data.TimingCueText;if(resultText)resultText.text="";
            float duration=Mathf.Max(.001f,data.TimingDuration),impact=data.ImpactTime/duration;
            SetRange(successZone,(data.ImpactTime+data.SuccessWindowStart)/duration,(data.ImpactTime+data.SuccessWindowEnd)/duration);
            SetRange(perfectZone,(data.ImpactTime+data.PerfectWindowStart)/duration,(data.ImpactTime+data.PerfectWindowEnd)/duration);
            SetPoint(impactLine,impact);SetPoint(movingCursor,0);if(movingCursor){movingCursor.gameObject.SetActive(true);movingCursor.SetAsLastSibling();}if(impactLine){impactLine.gameObject.SetActive(true);impactLine.SetAsLastSibling();}if(playerInputMarker)playerInputMarker.gameObject.SetActive(false);
            if(animator)animator.SetTrigger("Show");
        }
        public void SetProgress(float normalized)
        {
            if(submitted)return;SetPoint(movingCursor,normalized);
            if(timingCueText)timingCueText.text=command!=null&&normalized>=(command.ImpactTime+command.PerfectWindowStart)/Mathf.Max(.001f,command.TimingDuration)?"NOW":normalized<.12f?"READY":"TAP";
        }
        public void RecordInput(float normalized){submitted=true;SetPoint(movingCursor,normalized);SetPoint(playerInputMarker,normalized);if(playerInputMarker){playerInputMarker.gameObject.SetActive(true);playerInputMarker.SetAsLastSibling();}if(timingCueText)timingCueText.text="STOP";}
        public void ShowResult(SkillActiveCommandResult result)
        {
            if(resultText)resultText.text=$"{result.TimingGrade.ToString().ToUpperInvariant()}   DMG ×{result.DamageMultiplier:0.00}   BREAK ×{result.BreakMultiplier:0.00}";
        }
        public void Hide(){submitted=false;gameObject.SetActive(false);}
        public void OnPointerDown(PointerEventData eventData){if(!submitted&&battle)battle.SubmitPlayerSkillTimingInput();}
        static void SetRange(RectTransform target,float min,float max){if(!target)return;target.anchorMin=new Vector2(Mathf.Clamp01(min),target.anchorMin.y);target.anchorMax=new Vector2(Mathf.Clamp01(max),target.anchorMax.y);target.offsetMin=new Vector2(0,target.offsetMin.y);target.offsetMax=new Vector2(0,target.offsetMax.y);}
        static void SetPoint(RectTransform target,float value)
        {
            if(!target)return;value=Mathf.Clamp01(value);target.anchorMin=new Vector2(value,target.anchorMin.y);target.anchorMax=new Vector2(value,target.anchorMax.y);
            var size=target.sizeDelta;if(Mathf.Abs(size.x)<2)size.x=target.name.Contains("Impact")?6f:18f;target.sizeDelta=size;target.anchoredPosition=new Vector2(0,target.anchoredPosition.y);
        }
    }
}
