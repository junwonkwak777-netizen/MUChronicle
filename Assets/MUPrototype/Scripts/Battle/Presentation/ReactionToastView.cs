using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    public sealed class ReactionToastView : MonoBehaviour
    {
        struct Entry { public string message; public Color color; public float duration; }
        [SerializeField] CanvasGroup group; [SerializeField] TMP_Text label;
        readonly Queue<Entry> queue = new Queue<Entry>();
        Coroutine routine; string currentMessage;
        public bool IsShowing=>routine!=null||queue.Count>0;
        public int QueuedCount=>queue.Count;
        public void Show(string message, Color color, float duration = .85f)
        {
            // StartCoroutine cannot run on an inactive component. The toast is kept
            // inactive between presentations, so wake it before starting animation.
            if (message == currentMessage || QueueContains(message)) return;
            queue.Enqueue(new Entry { message=message, color=color, duration=duration });
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (isActiveAndEnabled && routine == null) routine = StartCoroutine(Process());
        }
        bool QueueContains(string message) { foreach (var entry in queue) if (entry.message == message) return true; return false; }
        IEnumerator Process()
        {
            while (queue.Count > 0)
            {
                var entry = queue.Dequeue(); currentMessage = entry.message;
                if (label) { label.text = entry.message; label.color = entry.color; }
                float t = 0;
                while (t < .15f) { t += Time.unscaledDeltaTime; if (group) group.alpha = Mathf.Clamp01(t / .15f); transform.localScale = Vector3.one * Mathf.Lerp(.9f, 1f, Mathf.Clamp01(t / .15f)); yield return null; }
                yield return new WaitForSecondsRealtime(Mathf.Max(0, entry.duration - .3f)); t = 0;
                while (t < .15f) { t += Time.unscaledDeltaTime; if (group) group.alpha = 1f - Mathf.Clamp01(t / .15f); yield return null; }
                currentMessage = null;
            }
            routine = null; gameObject.SetActive(false);
        }
        public void Clear() { queue.Clear(); currentMessage=null; if(routine!=null)StopCoroutine(routine);routine=null;if(group)group.alpha=0;gameObject.SetActive(false); }
        void OnDisable() { if (queue.Count == 0) routine = null; }
    }
}
