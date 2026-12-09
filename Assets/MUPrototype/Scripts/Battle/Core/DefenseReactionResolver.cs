using System;

namespace MUPrototype.Battle.Core
{
    public static class DefenseReactionResolver
    {
        public static ReactionOutcome Resolve(
            ReactionType reaction,
            TimingResult timing,
            int incomingDamage)
        {
            if (incomingDamage < 0)
                throw new ArgumentOutOfRangeException(nameof(incomingDamage));

            bool success = timing == TimingResult.Success ||
                           timing == TimingResult.Perfect;
            switch (reaction)
            {
                case ReactionType.Guard:
                    int damagePercent = timing == TimingResult.Perfect
                        ? 20
                        : timing == TimingResult.Success ? 40 : 100;
                    return new ReactionOutcome(
                        reaction, timing,
                        Percent(incomingDamage, damagePercent), 0);
                case ReactionType.Dodge:
                    return new ReactionOutcome(
                        reaction, timing,
                        success ? 0 : incomingDamage, 0);
                case ReactionType.Parry:
                    return new ReactionOutcome(
                        reaction, timing,
                        success ? 0 : incomingDamage,
                        timing == TimingResult.Perfect ? 100 : 0);
                default:
                    throw new ArgumentOutOfRangeException(nameof(reaction));
            }
        }

        private static int Percent(int value, int percent)
        {
            return (value * percent + 99) / 100;
        }
    }
}
