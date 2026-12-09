using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MUPrototype.Battle.Presentation
{
    public sealed class BattleResultOverlayView : MonoBehaviour
    {
        [SerializeField] TMP_Text title, summary; [SerializeField] Button restartButton; bool restarting;
        public event Action RestartRequested;
        void Awake(){if(restartButton)restartButton.onClick.AddListener(Restart);}
        void OnDestroy(){if(restartButton)restartButton.onClick.RemoveListener(Restart);}
        public void Show(bool victory,bool resonanceVictory=false){restarting=false;gameObject.SetActive(true);if(title)title.text=resonanceVictory?"트라우마 공명 완료":victory?"전투 승리":"전투 패배";if(summary)summary.text=resonanceVictory?"봉인의 공포 → 봉인의 맹세\n변화 스킬 ‘공명하는 흑염’ 영구 해금\n\n흑마법사: “잊지는 않겠다. 하지만 더 이상 혼자 짊어지지도 않겠다.”":victory?"보스를 처치했습니다.":"파티가 전투 불능 상태입니다.";if(restartButton)restartButton.interactable=true;}
        public void Hide(){gameObject.SetActive(false);}
        void Restart(){if(restarting)return;Debug.Log("[BattleResult] Restart button clicked.");restarting=true;if(restartButton)restartButton.interactable=false;Time.timeScale=1f;RestartRequested?.Invoke();}
    }
}
