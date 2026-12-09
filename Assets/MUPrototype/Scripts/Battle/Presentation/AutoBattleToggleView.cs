using System;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class AutoBattleToggleView : MonoBehaviour
    {
        [SerializeField] Toggle toggle; [SerializeField] Image onGlow, track, handle; [SerializeField] TMPro.TMP_Text stateText; bool suppress; public event Action<bool> Changed;
        void Awake() { if (toggle) toggle.onValueChanged.AddListener(value => { if (!suppress) Changed?.Invoke(value); Refresh(value); }); gameObject.SetActive(false); }
        public void SetValue(bool value) { suppress = true; if (toggle) toggle.isOn = value; suppress = false; Refresh(value); }
        void Refresh(bool value) { if (onGlow) onGlow.gameObject.SetActive(value); if (track) track.color = value ? new Color(.65f, .38f, .85f) : new Color(.18f, .18f, .2f); if (stateText) stateText.text = value ? "AUTO ON" : "AUTO OFF"; if (handle) { var rt = (RectTransform)handle.transform; rt.anchorMin = rt.anchorMax = new Vector2(value ? .78f : .22f, .5f); rt.anchoredPosition = Vector2.zero; } }
    }
}
