using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class BreakGaugeView : MonoBehaviour
    {
        [SerializeField] Image fill,flash;
        [SerializeField] TMP_Text valueText,breakText;
        float shown=1,target=1,flashUntil;
        int previous=-1;
        public void SetValue(int current,int maximum)
        {
            maximum=Mathf.Max(1,maximum);current=Mathf.Clamp(current,0,maximum);target=(float)current/maximum;
            if(previous>=0&&current<previous)flashUntil=Time.unscaledTime+.18f;previous=current;
            if(valueText)valueText.text=$"BREAK  {current:N0} / {maximum:N0}";
            if(breakText)breakText.gameObject.SetActive(current<=0);
        }
        void Update()
        {
            shown=Mathf.MoveTowards(shown,target,Time.unscaledDeltaTime*3.5f);if(fill)fill.fillAmount=shown;
            if(flash)flash.color=new Color(1f,.65f,.12f,Time.unscaledTime < flashUntil ? .55f : 0f);
        }
    }
}
