using System;

namespace MUPrototype.Battle.Core
{
    public readonly struct DefenseTimingSettings
    {
        public static DefenseTimingSettings Default =>
            new DefenseTimingSettings(
                guardEarly: 0.70f, guardLate: 0.10f,
                perfectGuardEarly: 0.15f, perfectGuardLate: 0.05f,
                dodgeEarly: 0.30f, dodgeLate: 0.10f,
                parryEarly: 0.15f, parryLate: 0.07f,
                perfectParryEarly: 0.06f, perfectParryLate: 0.03f);

        public DefenseTimingSettings(
            float guardEarly, float guardLate,
            float perfectGuardEarly, float perfectGuardLate,
            float dodgeEarly, float dodgeLate,
            float parryEarly, float parryLate,
            float perfectParryEarly, float perfectParryLate)
        {
            GuardEarly = Validate(guardEarly);
            GuardLate = Validate(guardLate);
            PerfectGuardEarly = Validate(perfectGuardEarly);
            PerfectGuardLate = Validate(perfectGuardLate);
            DodgeEarly = Validate(dodgeEarly);
            DodgeLate = Validate(dodgeLate);
            ParryEarly = Validate(parryEarly);
            ParryLate = Validate(parryLate);
            PerfectParryEarly = Validate(perfectParryEarly);
            PerfectParryLate = Validate(perfectParryLate);
        }

        public float GuardEarly { get; }
        public float GuardLate { get; }
        public float PerfectGuardEarly { get; }
        public float PerfectGuardLate { get; }
        public float DodgeEarly { get; }
        public float DodgeLate { get; }
        public float ParryEarly { get; }
        public float ParryLate { get; }
        public float PerfectParryEarly { get; }
        public float PerfectParryLate { get; }

        private static float Validate(float value)
        {
            if (value < 0f)
                throw new ArgumentOutOfRangeException(nameof(value));
            return value;
        }
    }
}
