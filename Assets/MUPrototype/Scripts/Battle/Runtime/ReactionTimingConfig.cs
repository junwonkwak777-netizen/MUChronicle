using MUPrototype.Battle.Core;
using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    [CreateAssetMenu(fileName = "ReactionTimingConfig", menuName = "MU Prototype/Battle/Reaction Timing Config")]
    public sealed class ReactionTimingConfig : ScriptableObject
    {
        [Min(.1f)] public float Duration = 1.8f;
        [Range(0,1)] public float ImpactPoint = .82f;
        public Vector2 GuardSuccessRange = new Vector2(.30f, .82f);
        public Vector2 EvadeSuccessRange = new Vector2(.58f, .82f);
        public Vector2 ParrySuccessRange = new Vector2(.76f, .86f);
        public Vector2 PerfectGuardRange = new Vector2(.74f, .80f);
        public Vector2 PerfectEvadeRange = new Vector2(.75f, .81f);
        public Vector2 PerfectParryRange = new Vector2(.805f, .835f);
        [Min(.1f)] public float SelectionDuration = 1.5f;
        public AnimationCurve CursorMovementCurve = AnimationCurve.Linear(0, 0, 1, 1);
        [Min(0)] public float ResultHoldDuration = .65f;
        public bool UsePingPong;
        public bool PauseBattleDuringReaction;
        public bool AllowKeyboardInput = true;
        public bool AllowPointerInput = true;

        public Vector2 Range(ReactionType type) => type == ReactionType.Guard ? GuardSuccessRange : type == ReactionType.Dodge ? EvadeSuccessRange : ParrySuccessRange;
        public Vector2 PerfectRange(ReactionType type) => type == ReactionType.Guard ? PerfectGuardRange : type == ReactionType.Dodge ? PerfectEvadeRange : PerfectParryRange;
        public TimingResult Evaluate(ReactionType type, float normalized)
        {
            normalized = Mathf.Clamp01(normalized);
            var perfect = PerfectRange(type);
            if (normalized >= perfect.x && normalized <= perfect.y) return TimingResult.Perfect;
            var range = Range(type); return normalized >= range.x && normalized <= range.y ? TimingResult.Success : TimingResult.Miss;
        }
    }
}
