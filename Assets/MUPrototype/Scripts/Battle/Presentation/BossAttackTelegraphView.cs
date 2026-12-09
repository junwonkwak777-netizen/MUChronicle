using TMPro;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    public sealed class BossAttackTelegraphView : MonoBehaviour
    {
        [SerializeField] TMP_Text attackName, detail, target;

        public void SetData(ReactionPromptUIData data)
        {
            if (attackName) attackName.text = data == null ? "" : data.AttackName;
            if (detail) detail.text = data == null ? "" :
                $"대상: {(data.TargetCharacterIds.Count>0?data.TargetCharacterIds[0]:data.TargetType)} · {data.HitCount}회 공격"+
                (string.IsNullOrEmpty(data.SequenceText)?"":$"\n{data.SequenceText}");
            if (target) target.text = data == null ? "" :
                $"대응: 가드 {(data.GuardAvailable ? "가능" : "불가")} · " +
                $"회피 {(data.EvadeAvailable ? "가능" : "불가")} · " +
                $"패링 {(data.ParryAvailable ? "가능" : "불가")}";
        }
    }
}
