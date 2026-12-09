using System.Collections;
using MUPrototype.Battle.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    [DisallowMultipleComponent]
    public sealed class ErosionStateOverlay : MonoBehaviour
    {
        PartyBattleController battle;
        GameObject overlay;
        CanvasGroup group;
        Coroutine routine;

        public void Bind(PartyBattleController controller)
        {
            if (battle == controller) return;
            if (battle) battle.TraumaCutsceneCompleted -= Show;
            battle = controller;
            if (battle) battle.TraumaCutsceneCompleted += Show;
        }

        public void Show()
        {
            EnsureOverlay();
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(ShowForTwoSeconds());
        }

        void EnsureOverlay()
        {
            if (overlay) return;
            overlay = new GameObject("ErosionStateChangeOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            overlay.transform.SetParent(null, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1100;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            group = overlay.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(overlay.transform, false);
            var panelRect = (RectTransform)panel.transform;
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(.5f, .58f);
            panelRect.sizeDelta = new Vector2(680, 330);
            panel.GetComponent<Image>().color = new Color(.035f, .012f, .05f, .96f);

            CreateText(panel.transform, "Title", "침식 상태 발현", 34, new Vector2(0, .77f), Vector2.one, new Color(.86f, .32f, 1f));
            CreateText(panel.transform, "States", "침식 100\n카오스 합동기 잠금\n방어 판정 구간 축소\n흑마법사 스킬 변질", 25, new Vector2(.08f, .08f), new Vector2(.92f, .76f), Color.white);
            overlay.SetActive(false);
        }

        void CreateText(Transform parent, string name, string content, float size, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = new Vector2(12, 8); rect.offsetMax = new Vector2(-12, -8);
            var text = go.GetComponent<TextMeshProUGUI>();
            var source = GetComponentInChildren<TMP_Text>(true);
            if (source) text.font = source.font;
            text.text = content; text.fontSize = size; text.alignment = TextAlignmentOptions.Center; text.color = color; text.raycastTarget = false;
        }

        IEnumerator ShowForTwoSeconds()
        {
            overlay.SetActive(true); group.alpha = 1f;
            yield return new WaitForSecondsRealtime(1.65f);
            float elapsed = 0f;
            while (elapsed < .35f) { elapsed += Time.unscaledDeltaTime; group.alpha = 1f - Mathf.Clamp01(elapsed / .35f); yield return null; }
            group.alpha = 0f; overlay.SetActive(false); routine = null;
        }

        void OnDestroy()
        {
            if (battle) battle.TraumaCutsceneCompleted -= Show;
            if (overlay) Destroy(overlay);
        }
    }
}
