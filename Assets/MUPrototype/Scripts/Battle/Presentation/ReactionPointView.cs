using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class ReactionPointView : MonoBehaviour
    {
        [SerializeField] Button button; [SerializeField] Image ring; [SerializeField] TMP_Text title, bonus, turns; ReactionPointUIData data; Coroutine pulse;
        public event Action<string> Clicked;
        void Awake() { if (button) button.onClick.AddListener(() => { if (data != null && data.IsTargetable) Clicked?.Invoke(data.ReactionPointId); });BuildTargetIcon(); }
        void BuildTargetIcon()
        {
            if(!ring)return;ring.sprite=CreateTargetSprite();ring.preserveAspect=true;ring.color=Color.white;
        }
        static Sprite CreateTargetSprite()
        {
            const int size=128;var texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="WeakPointTargetIcon"};var pixels=new Color32[size*size];
            Vector2 center=Vector2.one*(size-1)*.5f;float outer=size*.45f,inner=size*.26f,dot=size*.075f,line=size*.035f;
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float distance=Vector2.Distance(new Vector2(x,y),center);bool rings=Mathf.Abs(distance-outer)<line||Mathf.Abs(distance-inner)<line;
                bool cross=(Mathf.Abs(x-center.x)<line&&distance<outer+line)||(Mathf.Abs(y-center.y)<line&&distance<outer+line);bool core=distance<dot;
                if(!rings&&!cross&&!core){pixels[y*size+x]=new Color32(0,0,0,0);continue;}
                byte red=255,green=(byte)Mathf.Lerp(75,0,(float)x/(size-1));pixels[y*size+x]=new Color32(red,green,15,255);
            }
            texture.SetPixels32(pixels);texture.Apply();return Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100);
        }
        public void SetData(ReactionPointUIData value)
        {
            data = value; gameObject.SetActive(value != null && value.IsExposed); if (value == null) return;
            if (title) title.text = value.DisplayName; if (bonus) bonus.text = $"피해 +{Mathf.RoundToInt((value.DamageMultiplier - 1f) * 100)}%  브레이크 +{Mathf.RoundToInt((value.BreakMultiplier - 1f) * 100)}%";
            if (turns) turns.text = value.StackCount > 1 ? $"{value.RemainingTurns}턴 · ×{value.StackCount}" : $"{value.RemainingTurns}턴"; if (button) button.interactable = value.IsTargetable; if (ring) ring.color = value.IsTargetable ? new Color(1f, .7f, .15f) : new Color(.5f, .5f, .5f);
            if(pulse!=null)StopCoroutine(pulse);pulse=StartCoroutine(Pulse());
        }
        public void SetSelected(bool selected) { transform.localScale = selected ? Vector3.one * 1.1f : Vector3.one; if (ring) ring.color = selected ? Color.white : new Color(1f, .7f, .15f); }
        public void ResetForPool()
        {
            if(pulse!=null){StopCoroutine(pulse);pulse=null;}data=null;transform.localScale=Vector3.one;if(button)button.interactable=false;
            if(title)title.text="";if(bonus)bonus.text="";if(turns)turns.text="";
        }
        System.Collections.IEnumerator Pulse()
        {
            float t=0;while(t<.2f){t+=Time.unscaledDeltaTime;float p=Mathf.Clamp01(t/.2f);transform.localScale=Vector3.one*Mathf.Lerp(.82f,1.08f,p);yield return null;}
            t=0;while(t<.12f){t+=Time.unscaledDeltaTime;transform.localScale=Vector3.one*Mathf.Lerp(1.08f,data!=null&&data.IsSelected?1.1f:1f,Mathf.Clamp01(t/.12f));yield return null;}pulse=null;
        }
    }
}
