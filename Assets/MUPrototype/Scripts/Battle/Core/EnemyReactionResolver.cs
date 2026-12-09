using System;

namespace MUPrototype.Battle.Core
{
    public static class EnemyReactionResolver
    {
        public static ReactionOutcome Resolve(
            EnemyAttackPattern pattern,
            ReactionType reaction,
            float inputTime)
        {
            if (pattern == null)
                throw new ArgumentNullException(nameof(pattern));
            float offset = inputTime - pattern.ImpactTime;
            int incomingDamage = pattern.TotalDamage;

            switch (reaction)
            {
                case ReactionType.Guard:
                    if (Inside(offset,
                        pattern.PerfectGuardWindowStart,
                        pattern.PerfectGuardWindowEnd))
                        return Guard(pattern, TimingResult.Perfect,
                            incomingDamage, pattern.PerfectGuardDamageReduction);
                    if (Inside(offset,
                        pattern.GuardWindowStart,
                        pattern.GuardWindowEnd))
                        return Guard(pattern, TimingResult.Success,
                            incomingDamage, pattern.GuardDamageReduction);
                    return Guard(pattern, TimingResult.Miss, incomingDamage, 0);

                case ReactionType.Dodge:
                    bool perfectDodge = Inside(offset,
                        pattern.PerfectDodgeWindowStart,
                        pattern.PerfectDodgeWindowEnd);
                    bool dodged = Inside(offset,
                        pattern.DodgeWindowStart,
                        pattern.DodgeWindowEnd);
                    return new ReactionOutcome(
                        reaction,
                        perfectDodge
                            ? TimingResult.Perfect
                            : dodged ? TimingResult.Success : TimingResult.Miss,
                        dodged ? 0 : incomingDamage,
                        0);

                case ReactionType.Parry:
                    if (Inside(offset,
                        pattern.PerfectParryWindowStart,
                        pattern.PerfectParryWindowEnd))
                        return new ReactionOutcome(
                            reaction, TimingResult.Perfect, 0,
                            pattern.PerfectParryCounterDamage,
                            pattern.PerfectParryBreakDamage);
                    if (Inside(offset,
                        pattern.ParryWindowStart,
                        pattern.ParryWindowEnd))
                        return new ReactionOutcome(
                            reaction, TimingResult.Success, 0, 0,
                            pattern.ParryBreakDamage);
                    return new ReactionOutcome(
                        reaction, TimingResult.Miss, incomingDamage, 0);

                default:
                    throw new ArgumentOutOfRangeException(nameof(reaction));
            }
        }

        private static ReactionOutcome Guard(
            EnemyAttackPattern pattern,
            TimingResult timing,
            int damage,
            int reduction)
        {
            int received = (damage * (100 - reduction) + 99) / 100;
            return new ReactionOutcome(
                ReactionType.Guard, timing, received, 0);
        }

        private static bool Inside(float offset, float start, float end)
        {
            const float epsilon = 0.000001f;
            return offset >= start - epsilon && offset <= end + epsilon;
        }
    }
}
