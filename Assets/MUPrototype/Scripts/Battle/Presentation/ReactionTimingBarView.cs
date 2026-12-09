using System;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MUPrototype.Battle.Presentation
{
    public sealed class ReactionTimingBarView : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] RectTransform guardWindow,evadeWindow,parryWindow,perfectWindow,impactPoint,cursor,inputMarker;
        [SerializeField] TMP_Text remainingTimeText,resultText,debugText,selectedReactionName,instructionText;
        [SerializeField] CanvasGroup group;
        [SerializeField] bool showDebugInDevelopment=true;
        ReactionTimingConfig config;float position,windowScale=1f;bool submitted;
        public event Action SubmitRequested;
        public bool IsVisible=>gameObject.activeInHierarchy&&(!group||group.alpha>.01f);
        public bool CursorVisible=>cursor&&cursor.gameObject.activeInHierarchy;
        public bool InputMarkerVisible=>inputMarker&&inputMarker.gameObject.activeInHierarchy;
        public float CursorX=>cursor?cursor.anchorMin.x:0;

        public void Configure(ReactionTimingConfig value)
        {
            config=value;if(!config)return;
            ApplyRanges(ReactionType.Guard);SetPoint(impactPoint,config.ImpactPoint);
        }
        public void SetWindowScale(float scale)
        {
            if(!config)return;windowScale=Mathf.Clamp01(scale);
        }
        public void Show(ReactionType selected)
        {
            gameObject.SetActive(true);submitted=false;if(group){group.alpha=1;group.interactable=true;group.blocksRaycasts=true;}
            if(cursor){cursor.gameObject.SetActive(true);cursor.SetAsLastSibling();}SetPoint(cursor,0);
            if(impactPoint){impactPoint.gameObject.SetActive(true);impactPoint.SetAsLastSibling();}
            if(inputMarker)inputMarker.gameObject.SetActive(false);
            if(guardWindow)guardWindow.gameObject.SetActive(selected==ReactionType.Guard);
            if(evadeWindow)evadeWindow.gameObject.SetActive(selected==ReactionType.Dodge);
            if(parryWindow)parryWindow.gameObject.SetActive(selected==ReactionType.Parry);
            if(perfectWindow)perfectWindow.gameObject.SetActive(true);
            ApplyRanges(selected);
            string name=selected==ReactionType.Guard?"가드":selected==ReactionType.Dodge?"회피":"패링";
            if(selectedReactionName)selectedReactionName.text=name;
            if(instructionText)instructionText.text=$"{name} 타이밍에 맞춰 화면을 입력하세요";
            if(resultText)resultText.text="강조된 구간에 맞춰 입력하세요";
        }
        public void SetProgress(float normalized,float remaining)
        {
            if(submitted)return;position=Mathf.Clamp01(normalized);SetPoint(cursor,position);
            if(remainingTimeText)remainingTimeText.text=$"{Mathf.Max(0,remaining):0.0}";
        }
        public void SetSubmitted(ReactionType type,float normalized,TimingResult timing)
        {
            submitted=true;position=Mathf.Clamp01(normalized);SetPoint(cursor,position);SetPoint(inputMarker,position);
            if(inputMarker){inputMarker.gameObject.SetActive(true);inputMarker.SetAsLastSibling();}
            string reaction=type==ReactionType.Guard?"가드":type==ReactionType.Dodge?"회피":"패링";
            string result=timing==TimingResult.Perfect?"PERFECT":timing==TimingResult.Success?"SUCCESS":timing==TimingResult.NoInput?"NO INPUT":"NORMAL";
            if(resultText)resultText.text=$"{result}  ·  {reaction}";
            if(debugText)
            {
                debugText.gameObject.SetActive(showDebugInDevelopment&&(Debug.isDebugBuild||Application.isEditor));
                Vector2 range=config?config.Range(type):Vector2.zero;debugText.text=$"입력 {normalized:0.000}  판정 {range.x:0.000}~{range.y:0.000}";
            }
        }
        public void Hide(){submitted=false;if(group){group.alpha=0;group.interactable=false;group.blocksRaycasts=false;}gameObject.SetActive(false);}
        public void OnPointerDown(PointerEventData eventData){if(!submitted&&(!config||config.AllowPointerInput))SubmitRequested?.Invoke();}
        void Update(){if(!submitted&&gameObject.activeInHierarchy&&config&&config.AllowKeyboardInput&&Keyboard.current!=null&&Keyboard.current.spaceKey.wasPressedThisFrame)SubmitRequested?.Invoke();}
        void ApplyRanges(ReactionType selected)
        {
            if(!config)return;
            SetRange(guardWindow,Scaled(config.GuardSuccessRange,windowScale));SetRange(evadeWindow,Scaled(config.EvadeSuccessRange,windowScale));
            SetRange(parryWindow,Scaled(config.ParrySuccessRange,windowScale));SetRange(perfectWindow,Scaled(config.PerfectRange(selected),windowScale));
        }
        static void SetRange(RectTransform target,Vector2 range){if(!target)return;target.anchorMin=new Vector2(range.x,target.anchorMin.y);target.anchorMax=new Vector2(range.y,target.anchorMax.y);target.offsetMin=new Vector2(0,target.offsetMin.y);target.offsetMax=new Vector2(0,target.offsetMax.y);}
        static Vector2 Scaled(Vector2 range,float scale){float center=(range.x+range.y)*.5f;float half=(range.y-range.x)*.5f*scale;return new Vector2(center-half,center+half);}
        static void SetPoint(RectTransform target,float value)
        {
            if(!target)return;value=Mathf.Clamp01(value);target.anchorMin=new Vector2(value,target.anchorMin.y);target.anchorMax=new Vector2(value,target.anchorMax.y);
            var size=target.sizeDelta;if(Mathf.Abs(size.x)<2)size.x=target.name.Contains("Impact")?6f:18f;target.sizeDelta=size;target.anchoredPosition=new Vector2(0,target.anchoredPosition.y);
        }
    }
}
