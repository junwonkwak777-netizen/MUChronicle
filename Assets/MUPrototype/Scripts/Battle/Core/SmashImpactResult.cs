namespace MUPrototype.Battle.Core
{
    public readonly struct SmashImpactResult
    {
        public SmashImpactResult(int damage, int breakDamage)
        {
            Damage = damage;
            BreakDamage = breakDamage;
        }

        public int Damage { get; }
        public int BreakDamage { get; }
    }
}
