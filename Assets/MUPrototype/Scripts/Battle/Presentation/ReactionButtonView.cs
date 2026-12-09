using System;
using MUPrototype.Battle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class ReactionButtonView : MonoBehaviour
    {
        [SerializeField] Button button; [SerializeField] Image icon, selectedGlow; [SerializeField] TMP_Text title, description; ReactionType type;
        public event Action<ReactionType> Selected;
        void Awake() { if (button) button.onClick.AddListener(() => Selected?.Invoke(type)); }
        public void SetData(ReactionOptionUIData data) { type = data.Type; if (icon && data.Icon) icon.sprite = data.Icon; if (title) title.text = data.DisplayName; if (description) description.text = data.Description; if (button) button.interactable = data.IsAvailable; }
        public void SetSelected(bool value) { if (selectedGlow) selectedGlow.gameObject.SetActive(value); transform.localScale = value ? Vector3.one * 1.06f : Vector3.one; }
        public void SetLocked(bool value){if(button)button.interactable=!value;}
    }
}
