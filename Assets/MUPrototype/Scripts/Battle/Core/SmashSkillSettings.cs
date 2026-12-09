namespace MUPrototype.Battle.Core
{
    public readonly struct SmashSkillSettings
    {
        public static SmashSkillSettings Default =>
            new SmashSkillSettings(
                baseDamage: 250,
                breakDamage: 100,
                impactTime: 0.8f,
                timingWindows: TimingWindowSettings.BlackKnightSmash);

        public SmashSkillSettings(
            int baseDamage,
            int breakDamage,
            float impactTime,
            TimingWindowSettings timingWindows)
        {
            BaseDamage = baseDamage;
            BreakDamage = breakDamage;
            ImpactTime = impactTime;
            TimingWindows = timingWindows;
        }

        public int BaseDamage { get; }
        public int BreakDamage { get; }
        public float ImpactTime { get; }
        public TimingWindowSettings TimingWindows { get; }
    }
}
