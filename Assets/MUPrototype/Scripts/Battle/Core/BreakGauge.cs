using System;

namespace MUPrototype.Battle.Core
{
    public sealed class BreakGauge
    {
        public BreakGauge(int maxBreak)
        {
            if (maxBreak <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxBreak));
            MaxBreak = maxBreak;
            CurrentBreak = maxBreak;
        }

        public int MaxBreak { get; }
        public int CurrentBreak { get; private set; }
        public bool IsBroken => CurrentBreak == 0;

        public void ApplyBreakDamage(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount));
            CurrentBreak = Math.Max(0, CurrentBreak - amount);
        }

        public void Restore()
        {
            CurrentBreak = MaxBreak;
        }
    }
}
