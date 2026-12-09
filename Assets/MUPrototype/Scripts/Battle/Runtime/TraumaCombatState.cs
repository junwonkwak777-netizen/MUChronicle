using System;

namespace MUPrototype.Battle.Runtime
{
    public sealed class TraumaCombatState
    {
        public const int TimingPenaltyThreshold = 60;
        public const int CrisisThreshold = 100;

        public event Action Changed;
        public TraumaPhase Phase { get; private set; }
        public int Value { get; private set; }
        public bool ExecutionMarkActive { get; private set; }
        public bool ProtectedMarkedAlly { get; private set; }
        public bool ResonanceTimingBoostAvailable { get; private set; }
        public bool TeamSkillLocked => Phase == TraumaPhase.FearOfTheSeal && Value >= CrisisThreshold;
        public bool ErosionActive => TeamSkillLocked;
        public bool SupportLocked => TeamSkillLocked;
        public bool TimingPenaltyActive => Phase == TraumaPhase.FearOfTheSeal && Value >= TimingPenaltyThreshold;
        public float TimingWindowScale => ResonanceTimingBoostAvailable ? 1.25f : TimingPenaltyActive ? .72f : 1f;
        public string StateName => Phase == TraumaPhase.FearOfTheSeal ? "봉인의 공포" : "공명의 봉인";
        public string ResourceName => Phase == TraumaPhase.FearOfTheSeal ? "침식" : "공명";
        public string SkillName => Phase == TraumaPhase.FearOfTheSeal ? "봉인 낙인" : "공명 수호진";

        public void Reset()
        {
            Phase = TraumaPhase.FearOfTheSeal;
            Value = 0;
            ExecutionMarkActive = false;
            ProtectedMarkedAlly = false;
            ResonanceTimingBoostAvailable = false;
            Changed?.Invoke();
        }

        public int AddErosion(int amount)
        {
            if (amount <= 0 || Phase != TraumaPhase.FearOfTheSeal) return 0;
            int old = Value;
            Value = Math.Min(CrisisThreshold, Value + amount);
            if (old < CrisisThreshold && Value == CrisisThreshold) ExecutionMarkActive = true;
            Changed?.Invoke();
            return Value - old;
        }

        public void ActivateErosion()
        {
            if (Phase != TraumaPhase.FearOfTheSeal || Value >= CrisisThreshold) return;
            Value = CrisisThreshold;
            ExecutionMarkActive = true;
            Changed?.Invoke();
        }

        public bool ProtectMarkedAlly()
        {
            if (!ExecutionMarkActive || Phase != TraumaPhase.FearOfTheSeal) return false;
            ProtectedMarkedAlly = true;
            Changed?.Invoke();
            return true;
        }

        public bool TryTransform(bool sealChainParried)
        {
            if (Phase != TraumaPhase.FearOfTheSeal || !ExecutionMarkActive || !ProtectedMarkedAlly || !sealChainParried) return false;
            Phase = TraumaPhase.ResonantSeal;
            ExecutionMarkActive = false;
            ProtectedMarkedAlly = false;
            ResonanceTimingBoostAvailable = true;
            Changed?.Invoke();
            return true;
        }

        public bool TryOvercomeCollapse(int successfulResponses)
        {
            if (Phase != TraumaPhase.FearOfTheSeal || successfulResponses < 3) return false;
            Phase = TraumaPhase.ResonantSeal;
            Value = CrisisThreshold;
            ExecutionMarkActive = false;
            ProtectedMarkedAlly = false;
            ResonanceTimingBoostAvailable = true;
            Changed?.Invoke();
            return true;
        }

        public bool ConsumeResonanceTimingBoost()
        {
            if (!ResonanceTimingBoostAvailable) return false;
            ResonanceTimingBoostAvailable = false;
            Changed?.Invoke();
            return true;
        }
    }
}
