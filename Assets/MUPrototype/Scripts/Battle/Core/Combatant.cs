using System;

namespace MUPrototype.Battle.Core
{
    public sealed class Combatant
    {
        public Combatant(int maxHp)
        {
            if (maxHp <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxHp),
                    maxHp,
                    "Maximum HP must be greater than zero.");
            }

            MaxHp = maxHp;
            CurrentHp = maxHp;
        }

        public int MaxHp { get; }
        public int CurrentHp { get; private set; }
        public bool IsDefeated => CurrentHp == 0;

        public void ApplyDamage(int damage)
        {
            if (damage < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(damage),
                    damage,
                    "Damage cannot be negative.");
            }

            CurrentHp = Math.Max(0, CurrentHp - damage);
        }
    }
}
