using MUPrototype.Battle.Core;
using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    [CreateAssetMenu(
        fileName = "EnemyPattern",
        menuName = "MU Prototype/Battle/Enemy Pattern")]
    public sealed class EnemyPatternDefinition : ScriptableObject
    {
        [SerializeField] private string patternId;
        [SerializeField] private string displayName;
        [Min(0)] [SerializeField] private int damage;
        [Min(0f)] [SerializeField] private float telegraphDuration;
        [Min(0f)] [SerializeField] private float windupDuration = 1.1f;
        [Min(0f)] [SerializeField] private float impactTime = 1f;
        [Min(0f)] [SerializeField] private float recoveryDuration = 0.8f;
        [Min(0f)] [SerializeField] private float reactionConfirmDuration = 0.5f;
        [Min(0f)] [SerializeField] private float resultDisplayDuration = 0.8f;
        [Min(0f)] [SerializeField] private float perfectResultDisplayDuration = 1.1f;

        [Header("Guard — offsets relative to Impact")]
        [SerializeField] private bool canGuard;
        [SerializeField] private float guardWindowStart = -0.70f;
        [SerializeField] private float guardWindowEnd = 0.10f;
        [Range(0, 100)] [SerializeField] private int guardDamageReduction = 60;
        [SerializeField] private float perfectGuardWindowStart = -0.15f;
        [SerializeField] private float perfectGuardWindowEnd = 0.05f;
        [Range(0, 100)] [SerializeField] private int perfectGuardDamageReduction = 80;

        [Header("Dodge — offsets relative to Impact")]
        [SerializeField] private bool canDodge;
        [SerializeField] private float dodgeWindowStart = -0.30f;
        [SerializeField] private float dodgeWindowEnd = 0.10f;
        [SerializeField] private float perfectDodgeWindowStart = -0.10f;
        [SerializeField] private float perfectDodgeWindowEnd = 0.05f;

        [Header("Parry — offsets relative to Impact")]
        [SerializeField] private bool canParry;
        [SerializeField] private float parryWindowStart = -0.18f;
        [SerializeField] private float parryWindowEnd = 0.08f;
        [Min(0)] [SerializeField] private int parryBreakDamage = 50;
        [SerializeField] private float perfectParryWindowStart = -0.07f;
        [SerializeField] private float perfectParryWindowEnd = 0.04f;
        [Min(0)] [SerializeField] private int perfectParryBreakDamage = 100;
        [Min(0)] [SerializeField] private int perfectParryCounterDamage = 100;

        [Header("Legacy / Multi-hit")]
        [Min(0f)] [SerializeField] private float hitDelay;
        [Min(1)] [SerializeField] private int hitCount = 1;
        [Min(0)] [SerializeField] private int breakDamage;
        [SerializeField] private Color debugColor = Color.white;
        [Header("Targeting")]
        [SerializeField] private SkillTargetType targetType = SkillTargetType.Single;

        public string PatternId => patternId;
        public string DisplayName => displayName;
        public int Damage => damage;
        public float TelegraphDuration => telegraphDuration;
        public float WindupDuration => windupDuration;
        public float ImpactTime => impactTime;
        public float RecoveryDuration => recoveryDuration;
        public float AnnouncementDuration => telegraphDuration;
        public float ReactionConfirmDuration => reactionConfirmDuration;
        public float ResultDisplayDuration => resultDisplayDuration;
        public float PerfectResultDisplayDuration => perfectResultDisplayDuration;
        public float GuardWindowStart => guardWindowStart;
        public float GuardWindowEnd => guardWindowEnd;
        public int GuardDamageReduction => guardDamageReduction;
        public float PerfectGuardWindowStart => perfectGuardWindowStart;
        public float PerfectGuardWindowEnd => perfectGuardWindowEnd;
        public int PerfectGuardDamageReduction => perfectGuardDamageReduction;
        public float DodgeWindowStart => dodgeWindowStart;
        public float DodgeWindowEnd => dodgeWindowEnd;
        public float PerfectDodgeWindowStart => perfectDodgeWindowStart;
        public float PerfectDodgeWindowEnd => perfectDodgeWindowEnd;
        public float ParryWindowStart => parryWindowStart;
        public float ParryWindowEnd => parryWindowEnd;
        public int ParryBreakDamage => parryBreakDamage;
        public float PerfectParryWindowStart => perfectParryWindowStart;
        public float PerfectParryWindowEnd => perfectParryWindowEnd;
        public int PerfectParryBreakDamage => perfectParryBreakDamage;
        public int PerfectParryCounterDamage => perfectParryCounterDamage;
        public float HitDelay => hitDelay;
        public int HitCount => hitCount;
        public bool CanGuard => canGuard;
        public bool CanDodge => canDodge;
        public bool CanParry => canParry;
        public int BreakDamage => breakDamage;
        public Color DebugColor => debugColor;
        public SkillTargetType TargetType => targetType;

        public EnemyAttackPattern ToCorePattern()
        {
            PlayerReactionOptions reactions = PlayerReactionOptions.None;

            if (canGuard)
            {
                reactions |= PlayerReactionOptions.Guard;
            }

            if (canDodge)
            {
                reactions |= PlayerReactionOptions.Dodge;
            }

            if (canParry)
            {
                reactions |= PlayerReactionOptions.Parry;
            }

            return new EnemyAttackPattern(
                patternId,
                displayName,
                damage,
                telegraphDuration,
                windupDuration,
                impactTime,
                recoveryDuration,
                reactionConfirmDuration,
                resultDisplayDuration,
                perfectResultDisplayDuration,
                hitCount,
                reactions,
                breakDamage,
                guardWindowStart,
                guardWindowEnd,
                guardDamageReduction,
                perfectGuardWindowStart,
                perfectGuardWindowEnd,
                perfectGuardDamageReduction,
                dodgeWindowStart,
                dodgeWindowEnd,
                perfectDodgeWindowStart,
                perfectDodgeWindowEnd,
                parryWindowStart,
                parryWindowEnd,
                parryBreakDamage,
                perfectParryWindowStart,
                perfectParryWindowEnd,
                perfectParryBreakDamage,
                perfectParryCounterDamage);
        }
    }
}
