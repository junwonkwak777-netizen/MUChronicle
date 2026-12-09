namespace MUPrototype.Battle.Core
{
    public readonly struct SmashOutcome
    {
        public SmashOutcome(
            TimingResult timing,
            float multiplier,
            int damage,
            int breakDamage)
        {
            Timing = timing;
            Multiplier = multiplier;
            Damage = damage;
            BreakDamage = breakDamage;
        }

        public TimingResult Timing { get; }
        public float Multiplier { get; }
        public int Damage { get; }
        public int BreakDamage { get; }
    }
}
