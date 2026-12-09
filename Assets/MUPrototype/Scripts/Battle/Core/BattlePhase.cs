namespace MUPrototype.Battle.Core
{
    public enum BattlePhase
    {
        Initializing,
        TurnSelection,
        PlayerCommand,
        PlayerActionWindup,
        PlayerSkillTiming,
        PlayerActionImpact,
        PlayerActionRecovery,
        CheckBattleResult,
        EnemyAttackAnnouncement,
        ReactionChoice,
        ReactionChoiceConfirmed,
        EnemyAttackWindup,
        ReactionTiming,
        EnemyImpact,
        ReactionResult,
        EnemyRecovery,
        TeamSkillWindup,
        TeamSkillImpact,
        TeamSkillRecovery,
        Stagger,
        Victory,
        Defeat
    }
}
