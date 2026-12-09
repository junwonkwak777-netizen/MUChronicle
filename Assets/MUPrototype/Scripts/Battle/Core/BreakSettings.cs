namespace MUPrototype.Battle.Core
{
    public readonly struct BreakSettings
    {
        public static BreakSettings Default =>
            new BreakSettings(
                maxBreak: 500,
                basicAttackBreakDamage: 30,
                smashBreakDamage: 100,
                parrySuccessBreakDamage: 50,
                perfectParryBreakDamage: 100,
                staggerDamagePercent: 130);

        public BreakSettings(
            int maxBreak,
            int basicAttackBreakDamage,
            int smashBreakDamage,
            int parrySuccessBreakDamage,
            int perfectParryBreakDamage,
            int staggerDamagePercent)
        {
            MaxBreak = maxBreak;
            BasicAttackBreakDamage = basicAttackBreakDamage;
            SmashBreakDamage = smashBreakDamage;
            ParrySuccessBreakDamage = parrySuccessBreakDamage;
            PerfectParryBreakDamage = perfectParryBreakDamage;
            StaggerDamagePercent = staggerDamagePercent;
        }

        public int MaxBreak { get; }
        public int BasicAttackBreakDamage { get; }
        public int SmashBreakDamage { get; }
        public int ParrySuccessBreakDamage { get; }
        public int PerfectParryBreakDamage { get; }
        public int StaggerDamagePercent { get; }
    }
}
