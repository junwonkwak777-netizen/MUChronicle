using System;

namespace MUPrototype.Battle.Core
{
    public static class ReactionResolver
    {
        private const int ParryCounterDamage = 100;

        public static ReactionOutcome Resolve(
            ReactionType selected,
            TimingResult timing,
            int incomingDamage)
        {
            if (incomingDamage < 0)
                throw new ArgumentOutOfRangeException(nameof(incomingDamage));

            switch (selected)
            {
                case ReactionType.Guard:
                    bool accurate =
                        timing == TimingResult.Success ||
                        timing == TimingResult.Great ||
                        timing == TimingResult.Perfect;
                    return new ReactionOutcome(
                        ReactionType.Guard,
                        timing,
                        Percent(incomingDamage, accurate ? 30 : 50),
                        0);

                case ReactionType.Dodge:
                    bool dodged =
                        timing == TimingResult.Success ||
                        timing == TimingResult.Great ||
                        timing == TimingResult.Perfect;
                    return new ReactionOutcome(
                        ReactionType.Dodge,
                        timing,
                        dodged ? 0 : incomingDamage,
                        0);

                case ReactionType.Parry:
                    if (timing == TimingResult.EarlyGuard)
                    {
                        return new ReactionOutcome(
                            ReactionType.Guard,
                            timing,
                            Percent(incomingDamage, 50),
                            0);
                    }

                    bool parried =
                        timing == TimingResult.Success ||
                        timing == TimingResult.Great ||
                        timing == TimingResult.Perfect;
                    return new ReactionOutcome(
                        ReactionType.Parry,
                        timing,
                        parried ? 0 : incomingDamage,
                        timing == TimingResult.Perfect ? ParryCounterDamage : 0);

                default:
                    throw new ArgumentOutOfRangeException(nameof(selected));
            }
        }

        private static int Percent(int value, int percent)
        {
            return (value * percent + 99) / 100;
        }
    }
}
