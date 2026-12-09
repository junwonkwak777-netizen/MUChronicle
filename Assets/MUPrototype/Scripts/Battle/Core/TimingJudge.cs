using System;

namespace MUPrototype.Battle.Core
{
    public sealed class TimingJudge
    {
        private const float BoundaryEpsilon = 0.000001f;

        public TimingJudge(TimingWindowSettings settings)
        {
            Settings = settings;
        }

        public TimingWindowSettings Settings { get; }

        public TimingResult Judge(float? inputTime, float targetTime)
        {
            if (targetTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(targetTime));
            if (!inputTime.HasValue)
                return TimingResult.Miss;
            if (inputTime.Value < 0f)
                throw new ArgumentOutOfRangeException(nameof(inputTime));

            float offset = inputTime.Value - targetTime;
            float absoluteOffset = Math.Abs(offset);
            if (absoluteOffset <= Settings.PerfectWindow + BoundaryEpsilon)
                return TimingResult.Perfect;
            if (absoluteOffset <= Settings.GreatWindow + BoundaryEpsilon)
                return TimingResult.Great;
            if (absoluteOffset <= Settings.SuccessWindow + BoundaryEpsilon)
                return TimingResult.Success;
            return offset < 0f ? Settings.EarlyResult : TimingResult.Miss;
        }
    }
}
