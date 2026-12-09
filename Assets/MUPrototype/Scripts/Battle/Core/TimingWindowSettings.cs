using System;

namespace MUPrototype.Battle.Core
{
    public readonly struct TimingWindowSettings
    {
        public static TimingWindowSettings Default =>
            new TimingWindowSettings(0.08f, 0.08f, 0.20f, TimingResult.EarlyGuard);

        public static TimingWindowSettings BlackKnightSmash =>
            new TimingWindowSettings(0.06f, 0.14f, 0.25f, TimingResult.Miss);

        public TimingWindowSettings(
            float perfectWindow,
            float greatWindow,
            float successWindow,
            TimingResult earlyResult)
        {
            if (perfectWindow < 0f)
                throw new ArgumentOutOfRangeException(nameof(perfectWindow));
            if (greatWindow < perfectWindow)
                throw new ArgumentOutOfRangeException(nameof(greatWindow));
            if (successWindow < greatWindow)
                throw new ArgumentOutOfRangeException(nameof(successWindow));

            PerfectWindow = perfectWindow;
            GreatWindow = greatWindow;
            SuccessWindow = successWindow;
            EarlyResult = earlyResult;
        }

        public float PerfectWindow { get; }
        public float GreatWindow { get; }
        public float SuccessWindow { get; }
        public TimingResult EarlyResult { get; }
    }
}
