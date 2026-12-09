using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform target; Rect last;
        void Awake() { target = (RectTransform)transform; Apply(); }
        void Update() { if (last != Screen.safeArea) Apply(); }
        void Apply() { last = Screen.safeArea; Vector2 min = last.position, max = last.position + last.size; min.x /= Screen.width; min.y /= Screen.height; max.x /= Screen.width; max.y /= Screen.height; target.anchorMin = min; target.anchorMax = max; target.offsetMin = target.offsetMax = Vector2.zero; }
    }
}
