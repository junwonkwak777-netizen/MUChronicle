using System;

namespace MUPrototype.Battle.Core
{
    public sealed class DefenseTimingJudge
    {
        private const float Epsilon = 0.000001f;

        public DefenseTimingJudge(DefenseTimingSettings settings)
        {
            Settings = settings;
        }

        public DefenseTimingSettings Settings { get; }

        public TimingResult Judge(
            ReactionType reaction,
            float inputTime,
            float impactTime)
        {
            if (inputTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(inputTime));
            if (impactTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(impactTime));

            float offset = inputTime - impactTime;
            switch (reaction)
            {
                case ReactionType.Guard:
                    if (Inside(offset,
                        Settings.PerfectGuardEarly,
                        Settings.PerfectGuardLate))
                        return TimingResult.Perfect;
                    return Inside(offset, Settings.GuardEarly, Settings.GuardLate)
                        ? TimingResult.Success
                        : TimingResult.Miss;

                case ReactionType.Dodge:
                    return Inside(offset, Settings.DodgeEarly, Settings.DodgeLate)
                        ? TimingResult.Success
                        : TimingResult.Miss;

                case ReactionType.Parry:
                    if (Inside(offset,
                        Settings.PerfectParryEarly,
                        Settings.PerfectParryLate))
                        return TimingResult.Perfect;
                    return Inside(offset, Settings.ParryEarly, Settings.ParryLate)
                        ? TimingResult.Success
                        : TimingResult.Miss;

                default:
                    throw new ArgumentOutOfRangeException(nameof(reaction));
            }
        }

        private static bool Inside(float offset, float early, float late)
        {
            return offset >= -early - Epsilon &&
                   offset <= late + Epsilon;
        }
    }
}
