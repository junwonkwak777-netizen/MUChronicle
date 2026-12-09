using System;

namespace MUPrototype.Battle.Core
{
    public readonly struct BattleConfig
    {
        public static BattleConfig Default =>
            new BattleConfig(
                playerMaxHp: 1000,
                enemyMaxHp: 12000,
                playerBasicAttackDamage: 100,
                enemyBasicAttackDamage: 150);

        public BattleConfig(
            int playerMaxHp,
            int enemyMaxHp,
            int playerBasicAttackDamage,
            int enemyBasicAttackDamage)
        {
            PlayerMaxHp = RequirePositive(playerMaxHp, nameof(playerMaxHp));
            EnemyMaxHp = RequirePositive(enemyMaxHp, nameof(enemyMaxHp));
            PlayerBasicAttackDamage =
                RequirePositive(playerBasicAttackDamage, nameof(playerBasicAttackDamage));
            EnemyBasicAttackDamage =
                RequirePositive(enemyBasicAttackDamage, nameof(enemyBasicAttackDamage));
        }

        public int PlayerMaxHp { get; }
        public int EnemyMaxHp { get; }
        public int PlayerBasicAttackDamage { get; }
        public int EnemyBasicAttackDamage { get; }

        private static int RequirePositive(int value, string parameterName)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Battle configuration values must be greater than zero.");
            }

            return value;
        }
    }
}
