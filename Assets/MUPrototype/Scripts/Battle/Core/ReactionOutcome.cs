namespace MUPrototype.Battle.Core
{
    public readonly struct ReactionOutcome
    {
        public ReactionOutcome(
            ReactionType resolvedReaction,
            TimingResult timing,
            int receivedDamage,
            int counterDamage,
            int breakDamage = 0)
        {
            ResolvedReaction = resolvedReaction;
            Timing = timing;
            ReceivedDamage = receivedDamage;
            CounterDamage = counterDamage;
            BreakDamage = breakDamage;
        }

        public ReactionType ResolvedReaction { get; }
        public TimingResult Timing { get; }
        public int ReceivedDamage { get; }
        public int CounterDamage { get; }
        public int BreakDamage { get; }
    }
}
