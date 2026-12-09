using System;

namespace MUPrototype.Battle.Core
{
    public enum DamageType { Normal, Critical, WeakPoint, ChaosCombo, Guarded, Reflected }

    [Serializable]
    public struct DamageResult
    {
        public string sourceId;
        public string targetId;
        public int amount;
        public DamageType damageType;
        public bool isCritical;
        public bool isWeakPoint;
        public bool isChaosCombo;
        public bool isGuarded;
        public bool isBlocked;
        public bool isMiss;
        public int remainingHP;
        public int maxHP;

        public float NormalizedHP => maxHP > 0 ? Math.Max(0f, Math.Min(1f, (float)remainingHP / maxHP)) : 0f;
    }
}
