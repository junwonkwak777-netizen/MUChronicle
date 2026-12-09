using System;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Input;
using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    [RequireComponent(typeof(ReactionInputController))]
    public sealed class ReactionBattleController : MonoBehaviour
    {
        [SerializeField] private EnemyPatternDefinition patternDefinition;
        [SerializeField] private float playerImpactDuration = 0.25f;

        private ReactionInputController input;
        private float phaseElapsed;
        private float enemyTimelineElapsed;
        private bool hasFocus = true;
        private int reactionInputSessionId;

        public event Action<BattleSession> SessionCreated;
        public BattleSession Session { get; private set; }
        public float PhaseElapsed => phaseElapsed;
        public float EnemyTimelineElapsed => enemyTimelineElapsed;
        public float EnemyImpactTime =>
            Session?.ActiveEnemyPattern?.ImpactTime ?? 0f;
        public float AnnouncementRemaining =>
            Session?.Phase == BattlePhase.EnemyAttackAnnouncement
                ? Mathf.Max(0f,
                    Session.ActiveEnemyPattern.AnnouncementDuration - phaseElapsed)
                : 0f;
        public float ImpactRemaining =>
            Session?.Phase == BattlePhase.ReactionTiming
                ? Session.ActiveEnemyPattern.ImpactTime - enemyTimelineElapsed
                : 0f;
        public float GaugeNormalizedPosition =>
            Session?.ActiveEnemyPattern == null
                ? 0f
                : Mathf.Clamp01(
                    enemyTimelineElapsed /
                    Mathf.Max(0.01f, Session.ActiveEnemyPattern.WindupDuration));
        public bool IsReactionInputActive =>
            Session?.Phase == BattlePhase.ReactionTiming &&
            !Session.HasReactionInput;
        public int ReactionInputSessionId => reactionInputSessionId;

        private void Awake()
        {
            input = GetComponent<ReactionInputController>();
            CreateSession();
        }

        private void OnDisable()
        {
            input?.Unbind(this);
            if (Session != null)
                Session.BattleStateChanged -= OnBattleStateChanged;
        }

        private void Update()
        {
            if (Session == null || Session.IsFinished || !hasFocus)
                return;

            float delta = Time.unscaledDeltaTime;
            phaseElapsed += delta;
            switch (Session.Phase)
            {
                case BattlePhase.PlayerActionImpact:
                    if (phaseElapsed >= playerImpactDuration)
                        Session.Advance();
                    break;
                case BattlePhase.CheckBattleResult:
                    if (Session.IsEnemyTurnPending)
                        Session.BeginEnemyTelegraph(
                            patternDefinition.ToCorePattern());
                    else
                        Session.Advance();
                    break;
                case BattlePhase.EnemyAttackAnnouncement:
                    if (phaseElapsed >=
                        Session.ActiveEnemyPattern.AnnouncementDuration)
                        Session.CompleteEnemyAttackAnnouncement();
                    break;
                case BattlePhase.ReactionChoice:
                    break;
                case BattlePhase.ReactionChoiceConfirmed:
                    if (phaseElapsed >=
                        Session.ActiveEnemyPattern.ReactionConfirmDuration)
                        Session.BeginEnemyAttackWindup();
                    break;
                case BattlePhase.EnemyAttackWindup:
                    Session.BeginReactionTiming();
                    break;
                case BattlePhase.ReactionTiming:
                    enemyTimelineElapsed += delta;
                    if (enemyTimelineElapsed >=
                        Session.ActiveEnemyPattern.WindupDuration)
                        Session.ResolveEnemyImpact(
                            Session.ActiveEnemyPattern.ImpactTime);
                    break;
                case BattlePhase.EnemyImpact:
                    Session.BeginReactionResult();
                    break;
                case BattlePhase.ReactionResult:
                    if (phaseElapsed >= CurrentResultDuration())
                        Session.BeginEnemyRecovery();
                    break;
                case BattlePhase.EnemyRecovery:
                case BattlePhase.Stagger:
                    if (phaseElapsed >=
                        (Session.ActiveEnemyPattern?.RecoveryDuration ?? 0.5f))
                        Session.Advance();
                    break;
            }
        }

        public bool ChooseReaction(ReactionType reaction)
        {
            return Session != null && Session.ChooseReaction(reaction);
        }

        public void RestartBattle()
        {
            input.Clear();
            if (Session != null)
                Session.BattleStateChanged -= OnBattleStateChanged;
            CreateSession();
        }

        private void CreateSession()
        {
            Session = new BattleSession(BattleConfig.Default);
            Session.BattleStateChanged += OnBattleStateChanged;
            Session.Start();
            phaseElapsed = 0f;
            enemyTimelineElapsed = 0f;
            SessionCreated?.Invoke(Session);
        }

        private void OnBattleStateChanged(BattlePhase previous, BattlePhase next)
        {
            input.Unbind(this);
            phaseElapsed = 0f;
            if (next == BattlePhase.EnemyAttackWindup)
                enemyTimelineElapsed = 0f;
            if (next == BattlePhase.ReactionTiming)
            {
                reactionInputSessionId++;
                input.Bind(this, OnReactionPointerDown);
            }
        }

        private void OnReactionPointerDown()
        {
            if (!IsReactionInputActive)
                return;
            Session.SubmitReactionInput(enemyTimelineElapsed);
            input.Unbind(this);
        }

        private float CurrentResultDuration()
        {
            ReactionOutcome? outcome = Session.LastReactionOutcome;
            return outcome.HasValue &&
                   outcome.Value.Timing == TimingResult.Perfect
                ? Session.ActiveEnemyPattern.PerfectResultDisplayDuration
                : Session.ActiveEnemyPattern.ResultDisplayDuration;
        }

        private void OnApplicationFocus(bool focused)
        {
            hasFocus = focused;
        }
    }
}
