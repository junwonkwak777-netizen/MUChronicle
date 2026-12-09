using System;

namespace MUPrototype.Battle.Core
{
    public sealed class SmashSkillSession
    {
        private readonly TimingJudge judge;

        public SmashSkillSession(SmashSkillSettings settings)
        {
            Settings = settings;
            judge = new TimingJudge(settings.TimingWindows);
        }

        public SmashSkillSettings Settings { get; }
        public bool IsActive { get; private set; }
        public bool IsResolved { get; private set; }
        public float Elapsed { get; private set; }
        public SmashOutcome? Outcome { get; private set; }

        public void SelectSmash()
        {
            IsActive = true;
            IsResolved = false;
            Elapsed = 0f;
            Outcome = null;
        }

        public void Update(float deltaSeconds)
        {
            if (!IsActive || IsResolved)
                return;
            Elapsed += deltaSeconds;
            float missAt =
                Settings.ImpactTime + Settings.TimingWindows.SuccessWindow;
            if (Elapsed > missAt)
                Resolve(TimingResult.Miss);
        }

        public void Press()
        {
            if (!IsActive || IsResolved)
                return;
            Resolve(judge.Judge(Elapsed, Settings.ImpactTime));
        }

        private void Resolve(TimingResult timing)
        {
            float multiplier;
            switch (timing)
            {
                case TimingResult.Perfect: multiplier = 1.4f; break;
                case TimingResult.Great: multiplier = 1.2f; break;
                case TimingResult.Success: multiplier = 1f; break;
                default: multiplier = 0.8f; break;
            }

            int damage = (int)Math.Round(
                Settings.BaseDamage * multiplier,
                MidpointRounding.AwayFromZero);
            Outcome = new SmashOutcome(
                timing,
                multiplier,
                damage,
                Settings.BreakDamage);
            IsResolved = true;
            IsActive = false;
        }
    }
}
