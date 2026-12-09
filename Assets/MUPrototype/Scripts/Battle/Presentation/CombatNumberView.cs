using System.Collections;
using System.Collections.Generic;
using MUPrototype.Battle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class CombatNumberView : MonoBehaviour
    {
        const int MaxVisible = 8;
        sealed class NumberItem { public TMP_Text Text; public string TargetId; public Vector2 Drift; }
        readonly Queue<NumberItem> pool = new Queue<NumberItem>();
        readonly List<NumberItem> active = new List<NumberItem>();
        TMP_FontAsset font;
        PartyBattlePresentation presentation;
        Canvas canvas;

        public void Configure(PartyBattlePresentation value)
        {
            presentation = value;
            canvas = GetComponentInParent<Canvas>();
        }

        public void Show(DamageResult result)
        {
            NumberItem item = pool.Count > 0 ? pool.Dequeue() : CreateItem();
            if (active.Count >= MaxVisible) Recycle(active[0]);
            active.Add(item);
            item.TargetId = result.targetId;
            item.Drift = new Vector2(Random.Range(-24f, 24f), 0);
            item.Text.gameObject.SetActive(true);
            item.Text.text = Format(result);
            item.Text.fontSize = result.isChaosCombo ? 88 : result.isCritical ? 76 : 64;
            item.Text.color = ColorFor(result);
            SetScreenPosition(item, Vector2.zero);
            StartCoroutine(Animate(item, result.isChaosCombo || result.isCritical));
        }

        public void Clear()
        {
            StopAllCoroutines();
            while (active.Count > 0) Recycle(active[0]);
        }

        NumberItem CreateItem()
        {
            var go = new GameObject("CombatNumberItem", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (!font) font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (font) text.font = font;
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(560, 110);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(4, -4);
            return new NumberItem { Text = text };
        }

        IEnumerator Animate(NumberItem item, bool emphasized)
        {
            var rt = item.Text.rectTransform;
            const float holdDuration = 1f;
            float time = 0, duration = emphasized ? .85f : .7f;
            item.Text.alpha = 1;
            while (time < holdDuration && item.Text)
            {
                time += Time.unscaledDeltaTime;
                SetScreenPosition(item, Vector2.zero);
                yield return null;
            }
            time = 0;
            while (time < duration && item.Text)
            {
                time += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(time / duration);
                rt.localScale = Vector3.one * Mathf.Lerp(emphasized ? 1.38f : 1.2f, 1f, Mathf.Min(1, p * 4));
                SetScreenPosition(item, Vector2.up * Mathf.Lerp(0, 90, p));
                item.Text.alpha = 1f - Mathf.SmoothStep(0, 1, p);
                yield return null;
            }
            Recycle(item);
        }

        void SetScreenPosition(NumberItem item, Vector2 rise)
        {
            if (!presentation || !presentation.TryGetDamageNumberPosition(item.TargetId, out var world)) return;
            Camera worldCamera = Camera.main;
            Camera uiCamera = canvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas ? canvas.worldCamera : worldCamera;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(worldCamera, world);
            var parent = item.Text.rectTransform.parent as RectTransform;
            if (parent && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out var local))
                item.Text.rectTransform.anchoredPosition = local + item.Drift + rise;
        }

        void Recycle(NumberItem item)
        {
            if (item == null || !item.Text) return;
            active.Remove(item);
            item.Text.text = "";
            item.Text.alpha = 1;
            item.Text.rectTransform.localScale = Vector3.one;
            item.Text.gameObject.SetActive(false);
            if (!pool.Contains(item)) pool.Enqueue(item);
        }

        static string Format(DamageResult result)
        {
            if (result.isMiss) return "MISS";
            string prefix = result.isChaosCombo ? "CHAOS  " : result.isWeakPoint ? "WEAK  " : result.isCritical ? "CRITICAL  " : "";
            return prefix + result.amount.ToString("N0");
        }

        static Color ColorFor(DamageResult result)
        {
            if (result.isMiss || result.isBlocked) return new Color(.65f, .78f, .85f);
            if (result.isChaosCombo) return new Color(1f, .25f, 1f);
            if (result.isCritical) return new Color(1f, .55f, 0f);
            if (result.isWeakPoint) return new Color(1f, .15f, .8f);
            return result.targetId == "boss" ? new Color(1f, .9f, 0f) : new Color(1f, .12f, .04f);
        }
    }
}
