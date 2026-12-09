using System;

namespace MUPrototype.Battle.Core
{
    public sealed class BattleSession
    {
        public event Action<ReactionOutcome> ReactionResult;
        public event Action<BattlePhase, BattlePhase> BattleStateChanged;

        private bool cancelNextEnemyAction;
        private bool playerActionResolved;
        private bool enemyImpactResolved;
        private bool enemyTurnPending;
        private ReactionType? selectedReaction;
        private float? reactionInputTime;

        public BattleSession(BattleConfig config)
            : this(config, BreakSettings.Default, DefenseTimingSettings.Default)
        {
        }

        public BattleSession(
            BattleConfig config,
            BreakSettings breakSettings)
            : this(config, breakSettings, DefenseTimingSettings.Default)
        {
        }

        public BattleSession(
            BattleConfig config,
            BreakSettings breakSettings,
            DefenseTimingSettings defenseTiming)
        {
            Config = config;
            BreakSettings = breakSettings;
            Player = new Combatant(config.PlayerMaxHp);
            Enemy = new Combatant(config.EnemyMaxHp);
            EnemyBreakGauge = new BreakGauge(breakSettings.MaxBreak);
            EnemyCondition = EnemyCondition.Normal;
            Phase = BattlePhase.PlayerCommand;
        }

        public BattleConfig Config { get; }
        public Combatant Player { get; }
        public Combatant Enemy { get; }
        public BreakSettings BreakSettings { get; }
        public BreakGauge EnemyBreakGauge { get; }
        public EnemyCondition EnemyCondition { get; private set; }
        public BattlePhase Phase { get; private set; }
        public EnemyAttackPattern ActiveEnemyPattern { get; private set; }
        public string TelegraphPatternName =>
            ActiveEnemyPattern == null ? string.Empty : ActiveEnemyPattern.DisplayName;
        public PlayerReactionOptions AvailableReactions =>
            ActiveEnemyPattern == null
                ? PlayerReactionOptions.None
                : ActiveEnemyPattern.AllowedReactions;
        public ReactionType? SelectedReaction => selectedReaction;
        public ReactionType? SubmittedReaction => selectedReaction;
        public float? ReactionInputTime => reactionInputTime;
        public bool HasReactionInput => reactionInputTime.HasValue;
        public float? ReactionInputOffset =>
            reactionInputTime.HasValue && ActiveEnemyPattern != null
                ? reactionInputTime.Value - ActiveEnemyPattern.ImpactTime
                : (float?)null;
        public ReactionOutcome? LastReactionOutcome { get; private set; }
        public bool IsEnemyTurnPending => enemyTurnPending;
        public bool IsFinished =>
            Phase == BattlePhase.Victory || Phase == BattlePhase.Defeat;

        public void Start()
        {
            RequirePhase(BattlePhase.PlayerCommand);
        }

        public void BeginPlayerAction()
        {
            RequirePhase(BattlePhase.PlayerCommand);
            playerActionResolved = false;
            TransitionTo(BattlePhase.PlayerActionWindup);
        }

        public void ResolvePlayerAction(int damage, int breakDamage)
        {
            RequirePhase(BattlePhase.PlayerActionWindup);
            if (playerActionResolved)
                throw new InvalidOperationException("Player action already resolved.");
            playerActionResolved = true;
            ApplyPlayerAttack(damage, breakDamage);
            enemyTurnPending = true;
            TransitionTo(BattlePhase.PlayerActionImpact);
        }

        public void ExecutePlayerBasicAttack()
        {
            BeginPlayerAction();
            ResolvePlayerAction(
                Config.PlayerBasicAttackDamage,
                BreakSettings.BasicAttackBreakDamage);
        }

        public void ExecutePlayerSkill(int damage, int breakDamage)
        {
            BeginPlayerAction();
            ResolvePlayerAction(damage, breakDamage);
        }

        public void BeginEnemyTelegraph(EnemyAttackPattern pattern)
        {
            RequirePhase(BattlePhase.CheckBattleResult);
            if (!enemyTurnPending)
                throw new InvalidOperationException("No enemy turn is pending.");
            if (TryFinishBattle())
                return;

            if (EnemyCondition == EnemyCondition.Staggered &&
                cancelNextEnemyAction)
            {
                cancelNextEnemyAction = false;
                enemyTurnPending = false;
                TransitionTo(BattlePhase.Stagger);
                return;
            }

            ActiveEnemyPattern =
                pattern ?? throw new ArgumentNullException(nameof(pattern));
            selectedReaction = null;
            reactionInputTime = null;
            enemyImpactResolved = false;
            TransitionTo(BattlePhase.EnemyAttackAnnouncement);
        }

        public void CompleteEnemyAttackAnnouncement()
        {
            RequirePhase(BattlePhase.EnemyAttackAnnouncement);
            TransitionTo(BattlePhase.ReactionChoice);
        }

        public bool ChooseReaction(ReactionType reaction)
        {
            if (Phase != BattlePhase.ReactionChoice)
                return false;
            if (selectedReaction.HasValue)
                return false;
            if (!IsReactionAllowed(reaction))
                return false;

            selectedReaction = reaction;
            TransitionTo(BattlePhase.ReactionChoiceConfirmed);
            return true;
        }

        public void BeginEnemyAttackWindup()
        {
            RequirePhase(BattlePhase.ReactionChoiceConfirmed);
            TransitionTo(BattlePhase.EnemyAttackWindup);
        }

        public void BeginReactionTiming()
        {
            RequirePhase(BattlePhase.EnemyAttackWindup);
            TransitionTo(BattlePhase.ReactionTiming);
        }

        public bool SubmitReactionInput(float inputTime)
        {
            if (Phase != BattlePhase.ReactionTiming)
                return false;
            if (inputTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(inputTime));
            if (HasReactionInput)
                return false;
            reactionInputTime = inputTime;
            return true;
        }

        public void ResolveEnemyImpact(float impactTime)
        {
            RequirePhase(BattlePhase.ReactionTiming);
            if (enemyImpactResolved)
                throw new InvalidOperationException("Enemy impact already resolved.");
            if (impactTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(impactTime));
            enemyImpactResolved = true;

            ReactionOutcome outcome;
            if (!HasReactionInput)
            {
                outcome = new ReactionOutcome(
                    ReactionType.Guard,
                    TimingResult.NoInput,
                    ActiveEnemyPattern.TotalDamage,
                    0);
            }
            else
            {
                outcome = EnemyReactionResolver.Resolve(
                    ActiveEnemyPattern,
                    selectedReaction.Value,
                    reactionInputTime.Value);
            }

            Player.ApplyDamage(outcome.ReceivedDamage);
            Enemy.ApplyDamage(outcome.CounterDamage);
            ApplyParryBreakDamage(outcome);
            LastReactionOutcome = outcome;
            enemyTurnPending = false;
            TransitionTo(BattlePhase.EnemyImpact);
            ReactionResult?.Invoke(outcome);
        }

        public void BeginReactionResult()
        {
            RequirePhase(BattlePhase.EnemyImpact);
            TransitionTo(BattlePhase.ReactionResult);
        }

        public void BeginEnemyRecovery()
        {
            RequirePhase(BattlePhase.ReactionResult);
            TransitionTo(BattlePhase.EnemyRecovery);
        }

        public void Advance()
        {
            switch (Phase)
            {
                case BattlePhase.PlayerActionImpact:
                    TransitionTo(BattlePhase.CheckBattleResult);
                    break;
                case BattlePhase.EnemyRecovery:
                    if (EnemyCondition == EnemyCondition.Staggered &&
                        cancelNextEnemyAction)
                    {
                        cancelNextEnemyAction = false;
                        TransitionTo(BattlePhase.Stagger);
                        break;
                    }
                    TransitionTo(BattlePhase.CheckBattleResult);
                    break;
                case BattlePhase.Stagger:
                    TransitionTo(BattlePhase.CheckBattleResult);
                    break;
                case BattlePhase.CheckBattleResult:
                    if (TryFinishBattle())
                        return;
                    if (enemyTurnPending)
                        throw new InvalidOperationException(
                            "Begin the pending enemy attack with BeginEnemyTelegraph.");
                    ResetTurnData();
                    TransitionTo(BattlePhase.PlayerCommand);
                    break;
                default:
                    throw new InvalidOperationException(
                        $"Cannot advance the battle from phase {Phase}.");
            }
        }

        private bool TryFinishBattle()
        {
            if (Player.IsDefeated)
            {
                TransitionTo(BattlePhase.Defeat);
                return true;
            }
            if (Enemy.IsDefeated)
            {
                TransitionTo(BattlePhase.Victory);
                return true;
            }
            return false;
        }

        private void ResetTurnData()
        {
            ActiveEnemyPattern = null;
            selectedReaction = null;
            reactionInputTime = null;
            LastReactionOutcome = null;
        }

        private bool IsReactionAllowed(ReactionType reaction)
        {
            PlayerReactionOptions option;
            switch (reaction)
            {
                case ReactionType.Guard: option = PlayerReactionOptions.Guard; break;
                case ReactionType.Dodge: option = PlayerReactionOptions.Dodge; break;
                case ReactionType.Parry: option = PlayerReactionOptions.Parry; break;
                default: return false;
            }
            return (AvailableReactions & option) != 0;
        }

        private void ApplyPlayerAttack(int damage, int breakDamage)
        {
            bool consumeStagger = EnemyCondition == EnemyCondition.Staggered;
            int finalDamage = consumeStagger
                ? Percent(damage, BreakSettings.StaggerDamagePercent)
                : damage;
            Enemy.ApplyDamage(finalDamage);

            if (consumeStagger)
            {
                EnemyBreakGauge.Restore();
                EnemyCondition = EnemyCondition.Normal;
                return;
            }
            ApplyBreakDamage(breakDamage);
        }

        private void ApplyParryBreakDamage(ReactionOutcome outcome)
        {
            if (outcome.ResolvedReaction != ReactionType.Parry)
                return;
            ApplyBreakDamage(outcome.BreakDamage);
        }

        private void ApplyBreakDamage(int amount)
        {
            if (EnemyCondition == EnemyCondition.Staggered)
                return;
            EnemyBreakGauge.ApplyBreakDamage(amount);
            if (!EnemyBreakGauge.IsBroken)
                return;
            EnemyCondition = EnemyCondition.Staggered;
            cancelNextEnemyAction = true;
        }

        private static int Percent(int value, int percent)
        {
            return (value * percent + 99) / 100;
        }

        private void RequirePhase(BattlePhase expected)
        {
            if (Phase != expected)
                throw new InvalidOperationException(
                    $"Expected phase {expected}, but the battle is in phase {Phase}.");
        }

        private void TransitionTo(BattlePhase next)
        {
            if (Phase == next)
                throw new InvalidOperationException(
                    $"Duplicate state transition to {next}.");
            BattlePhase previous = Phase;
            Phase = next;
            BattleStateChanged?.Invoke(previous, next);
        }
    }
}
