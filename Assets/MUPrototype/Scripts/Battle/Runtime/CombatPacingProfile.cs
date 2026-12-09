using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    public enum CombatPacingMode { Fast, Normal, Presentation }

    [CreateAssetMenu(fileName = "CombatPacingProfile", menuName = "MU Prototype/Battle/Combat Pacing Profile")]
    public sealed class CombatPacingProfile : ScriptableObject
    {
        [Header("Common")]
        public string ProfileName = "Presentation";
        [Min(.1f)] public float GlobalPacingMultiplier = 1f;
        [Min(0)] public float UITransitionDuration = .2f;
        [Min(0)] public float MinimumInputLockDuration = .15f;
        public bool AllowSkip;
        public bool AllowFastForward;

        [Header("Turn")]
        [Min(0)] public float BattleStartHold = .8f;
        [Min(0)] public float CurrentActorFocusHold = .4f;
        [Min(0)] public float BeforeCommandEnableHold = .2f;
        [Min(0)] public float AfterTurnEndHold = .25f;

        [Header("Player Skill")]
        [Min(0)] public float SkillSelectedHold = .25f;
        [Min(0)] public float SkillBannerMinimumHold = .7f;
        [Min(0)] public float BeforeSkillGaugeHold = .3f;
        [Min(0)] public float SkillGaugeReadyHold = .45f;
        [Min(0)] public float AfterSkillInputFreeze = .3f;
        [Min(0)] public float SkillTimingResultHold = .75f;
        [Min(0)] public float BeforeSkillImpactHold = .1f;
        [Min(0)] public float AfterSkillImpactHold = .5f;
        [Min(0)] public float SkillRecoveryHold = .25f;

        [Header("Boss Reaction")]
        [Min(0)] public float BossTurnFocusHold = .5f;
        [Min(0)] public float BossTelegraphMinimumHold = 1.1f;
        [Min(0)] public float BeforeReactionSelectionHold = .25f;
        [Min(0)] public float ReactionChoiceConfirmHold = .45f;
        [Min(0)] public float BeforeReactionGaugeHold = .3f;
        [Min(0)] public float ReactionGaugeReadyHold = .45f;
        [Min(0)] public float AfterReactionInputFreeze = .3f;
        [Min(0)] public float ReactionResultHold = .9f;
        [Min(0)] public float AfterBossImpactHold = .55f;
        [Min(0)] public float EnemyRecoveryHold = .3f;

        [Header("Special Result")]
        [Min(0)] public float WeaknessExposureHold = 1.1f;
        [Min(0)] public float BreakResultHold = 1.3f;
        [Min(0)] public float ChaosReadyHold = .9f;
        [Min(0)] public float TeamSkillReadyHold = .8f;
        [Min(0)] public float BossDefeatedHold = 1.2f;
        [Min(0)] public float VictoryPanelDelay = 1.2f;
        [Min(0)] public float DefeatPanelDelay = 1f;

        public float Hold(float seconds) => Mathf.Max(0, seconds * GlobalPacingMultiplier);

        public void ApplyDefaults(CombatPacingMode mode)
        {
            float scale = mode == CombatPacingMode.Presentation ? 1f : mode == CombatPacingMode.Normal ? .75f : .5f;
            ProfileName = mode.ToString();
            GlobalPacingMultiplier = 1f;
            UITransitionDuration = .2f * scale;
            MinimumInputLockDuration = .15f * scale;
            BattleStartHold = .8f * scale; CurrentActorFocusHold = .4f * scale; BeforeCommandEnableHold = .2f * scale; AfterTurnEndHold = .25f * scale;
            SkillSelectedHold = .25f * scale; SkillBannerMinimumHold = .7f * scale; BeforeSkillGaugeHold = .3f * scale;
            SkillGaugeReadyHold = .45f * scale; AfterSkillInputFreeze = .3f * scale; SkillTimingResultHold = .75f * scale;
            BeforeSkillImpactHold = .1f * scale; AfterSkillImpactHold = .5f * scale; SkillRecoveryHold = .25f * scale;
            BossTurnFocusHold = .5f * scale; BossTelegraphMinimumHold = 1.1f * scale; BeforeReactionSelectionHold = .25f * scale;
            ReactionChoiceConfirmHold = .45f * scale; BeforeReactionGaugeHold = .3f * scale; ReactionGaugeReadyHold = .45f * scale;
            AfterReactionInputFreeze = .3f * scale; ReactionResultHold = .9f * scale; AfterBossImpactHold = .55f * scale; EnemyRecoveryHold = .3f * scale;
            WeaknessExposureHold = 1.1f * scale; BreakResultHold = 1.3f * scale; ChaosReadyHold = .9f * scale;
            TeamSkillReadyHold = .8f * scale; BossDefeatedHold = 1.2f * scale; VictoryPanelDelay = 1.2f * scale; DefeatPanelDelay = 1f * scale;
            AllowSkip = mode != CombatPacingMode.Presentation;
            AllowFastForward = mode == CombatPacingMode.Fast;
        }

        public static CombatPacingProfile CreateRuntime(CombatPacingMode mode)
        {
            var profile = CreateInstance<CombatPacingProfile>();
            profile.hideFlags = HideFlags.HideAndDontSave;
            profile.ApplyDefaults(mode);
            return profile;
        }
    }
}
