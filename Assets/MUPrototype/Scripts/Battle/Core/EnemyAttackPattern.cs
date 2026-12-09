using System;

namespace MUPrototype.Battle.Core
{
    public sealed class EnemyAttackPattern
    {
        public EnemyAttackPattern(
            string patternId,
            string displayName,
            int damage,
            float telegraphDuration,
            float windupDuration,
            float impactTime,
            float recoveryDuration,
            float reactionConfirmDuration,
            float resultDisplayDuration,
            float perfectResultDisplayDuration,
            int hitCount,
            PlayerReactionOptions allowedReactions,
            int breakDamage,
            float guardWindowStart,
            float guardWindowEnd,
            int guardDamageReduction,
            float perfectGuardWindowStart,
            float perfectGuardWindowEnd,
            int perfectGuardDamageReduction,
            float dodgeWindowStart,
            float dodgeWindowEnd,
            float perfectDodgeWindowStart,
            float perfectDodgeWindowEnd,
            float parryWindowStart,
            float parryWindowEnd,
            int parryBreakDamage,
            float perfectParryWindowStart,
            float perfectParryWindowEnd,
            int perfectParryBreakDamage,
            int perfectParryCounterDamage)
        {
            if (string.IsNullOrWhiteSpace(patternId))
                throw new ArgumentException("Pattern ID is required.", nameof(patternId));
            if (string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("Display name is required.", nameof(displayName));
            if (damage < 0)
                throw new ArgumentOutOfRangeException(nameof(damage));
            if (telegraphDuration < 0f)
                throw new ArgumentOutOfRangeException(nameof(telegraphDuration));
            if (impactTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(impactTime));
            if (recoveryDuration < 0f)
                throw new ArgumentOutOfRangeException(nameof(recoveryDuration));
            if (reactionConfirmDuration < 0f ||
                resultDisplayDuration < 0f ||
                perfectResultDisplayDuration < 0f)
                throw new ArgumentOutOfRangeException(nameof(reactionConfirmDuration));
            if (windupDuration < impactTime)
                throw new ArgumentOutOfRangeException(nameof(windupDuration));
            if (hitCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(hitCount));
            if (breakDamage < 0 || parryBreakDamage < 0 ||
                perfectParryBreakDamage < 0 || perfectParryCounterDamage < 0)
                throw new ArgumentOutOfRangeException(nameof(breakDamage));

            ValidateWindow(guardWindowStart, guardWindowEnd);
            ValidateWindow(perfectGuardWindowStart, perfectGuardWindowEnd);
            ValidateWindow(dodgeWindowStart, dodgeWindowEnd);
            ValidateWindow(perfectDodgeWindowStart, perfectDodgeWindowEnd);
            ValidateWindow(parryWindowStart, parryWindowEnd);
            ValidateWindow(perfectParryWindowStart, perfectParryWindowEnd);
            ValidatePercent(guardDamageReduction);
            ValidatePercent(perfectGuardDamageReduction);

            PatternId = patternId;
            DisplayName = displayName;
            Damage = damage;
            TelegraphDuration = telegraphDuration;
            WindupDuration = windupDuration;
            ImpactTime = impactTime;
            RecoveryDuration = recoveryDuration;
            ReactionConfirmDuration = reactionConfirmDuration;
            ResultDisplayDuration = resultDisplayDuration;
            PerfectResultDisplayDuration = perfectResultDisplayDuration;
            HitCount = hitCount;
            AllowedReactions = allowedReactions;
            BreakDamage = breakDamage;
            GuardWindowStart = guardWindowStart;
            GuardWindowEnd = guardWindowEnd;
            GuardDamageReduction = guardDamageReduction;
            PerfectGuardWindowStart = perfectGuardWindowStart;
            PerfectGuardWindowEnd = perfectGuardWindowEnd;
            PerfectGuardDamageReduction = perfectGuardDamageReduction;
            DodgeWindowStart = dodgeWindowStart;
            DodgeWindowEnd = dodgeWindowEnd;
            PerfectDodgeWindowStart = perfectDodgeWindowStart;
            PerfectDodgeWindowEnd = perfectDodgeWindowEnd;
            ParryWindowStart = parryWindowStart;
            ParryWindowEnd = parryWindowEnd;
            ParryBreakDamage = parryBreakDamage;
            PerfectParryWindowStart = perfectParryWindowStart;
            PerfectParryWindowEnd = perfectParryWindowEnd;
            PerfectParryBreakDamage = perfectParryBreakDamage;
            PerfectParryCounterDamage = perfectParryCounterDamage;
        }

        public EnemyAttackPattern(
            string patternId,
            string displayName,
            int damage,
            float telegraphDuration,
            float hitDelay,
            int hitCount,
            PlayerReactionOptions allowedReactions,
            int breakDamage)
            : this(
                patternId, displayName, damage,
                1.2f, telegraphDuration + 0.10f, telegraphDuration, 0.5f,
                0.5f, 0.8f, 1.1f,
                hitCount, allowedReactions, breakDamage,
                -0.70f, 0.10f, 60,
                -0.15f, 0.05f, 80,
                -0.30f, 0.10f,
                -0.10f, 0.05f,
                -0.15f, 0.07f, 50,
                -0.06f, 0.03f, 100, 100)
        {
        }

        public string PatternId { get; }
        public string DisplayName { get; }
        public int Damage { get; }
        public float TelegraphDuration { get; }
        public float WindupDuration { get; }
        public float ImpactTime { get; }
        public float RecoveryDuration { get; }
        public float AnnouncementDuration => TelegraphDuration;
        public float ReactionConfirmDuration { get; }
        public float ResultDisplayDuration { get; }
        public float PerfectResultDisplayDuration { get; }
        public int HitCount { get; }
        public PlayerReactionOptions AllowedReactions { get; }
        public int BreakDamage { get; }
        public float GuardWindowStart { get; }
        public float GuardWindowEnd { get; }
        public int GuardDamageReduction { get; }
        public float PerfectGuardWindowStart { get; }
        public float PerfectGuardWindowEnd { get; }
        public int PerfectGuardDamageReduction { get; }
        public float DodgeWindowStart { get; }
        public float DodgeWindowEnd { get; }
        public float PerfectDodgeWindowStart { get; }
        public float PerfectDodgeWindowEnd { get; }
        public float ParryWindowStart { get; }
        public float ParryWindowEnd { get; }
        public int ParryBreakDamage { get; }
        public float PerfectParryWindowStart { get; }
        public float PerfectParryWindowEnd { get; }
        public int PerfectParryBreakDamage { get; }
        public int PerfectParryCounterDamage { get; }
        public int TotalDamage => checked(Damage * HitCount);

        private static void ValidateWindow(float start, float end)
        {
            if (start > end)
                throw new ArgumentException("Window start must be <= window end.");
        }

        private static void ValidatePercent(int value)
        {
            if (value < 0 || value > 100)
                throw new ArgumentOutOfRangeException(nameof(value));
        }
    }
}
