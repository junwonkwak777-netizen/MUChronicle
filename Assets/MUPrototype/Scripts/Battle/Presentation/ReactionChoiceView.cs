using System;
using MUPrototype.Battle.Core;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    public sealed class ReactionChoiceView : MonoBehaviour
    {
        [SerializeField] ReactionButtonView[] buttons; public event Action<ReactionType> Selected;
        void Awake() { for (int i = 0; i < buttons.Length; i++) if (buttons[i]) buttons[i].Selected += type => Selected?.Invoke(type); }
        public void Show(ReactionPromptUIData data) { gameObject.SetActive(true); for (int i = 0; i < buttons.Length; i++) if (buttons[i]) { buttons[i].SetData(data != null && i < data.Options.Count ? data.Options[i] : new ReactionOptionUIData { Type = (ReactionType)i, DisplayName = ((ReactionType)i).ToString() }); buttons[i].SetSelected(false); buttons[i].SetLocked(false); } }
        public void SetSelected(ReactionType type) { for (int i = 0; i < buttons.Length; i++) if (buttons[i]) buttons[i].SetSelected(i == (int)type); }
        public void LockSelection(ReactionType type){SetSelected(type);for(int i=0;i<buttons.Length;i++)if(buttons[i])buttons[i].SetLocked(true);}
    }
}
