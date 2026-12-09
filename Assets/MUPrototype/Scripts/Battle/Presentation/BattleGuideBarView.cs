using TMPro;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    public sealed class BattleGuideBarView : MonoBehaviour
    {
        [SerializeField] TMP_Text guideText; public void SetMessage(string value) { if (guideText) guideText.text = value; }
    }
}
