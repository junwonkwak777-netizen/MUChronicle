using UnityEngine;
using UnityEngine.EventSystems;

namespace MUPrototype.Battle.Presentation
{
    public sealed class RestartButtonDiagnostics : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
    {
        [SerializeField] bool enableDebugLogs = true;
        public void OnPointerEnter(PointerEventData eventData) { if (enableDebugLogs && (Debug.isDebugBuild || Application.isEditor)) Debug.Log("[BattleResult] Restart button PointerEnter."); }
        public void OnPointerDown(PointerEventData eventData) { if (enableDebugLogs && (Debug.isDebugBuild || Application.isEditor)) Debug.Log("[BattleResult] Restart button PointerDown."); }
    }
}
