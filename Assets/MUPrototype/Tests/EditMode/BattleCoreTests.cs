using System;
using MUPrototype.Battle.Core;
using NUnit.Framework;

namespace MUPrototype.Tests.EditMode
{
    public sealed class BattleCoreTests
    {
        private static EnemyAttackPattern TestPattern =>
            new EnemyAttackPattern(
                "test", "Test Attack", 150, 1f, 0.1f, 1,
                PlayerReactionOptions.Guard |
                PlayerReactionOptions.Dodge |
                PlayerReactionOptions.Parry,
                10);

        [Test]
        public void ApplyDamage_ReducesAndClampsHp()
        {
            var combatant = new Combatant(100);
            combatant.ApplyDamage(150);
            Assert.That(combatant.CurrentHp, Is.Zero);
            Assert.That(combatant.IsDefeated, Is.True);
        }

        [Test]
        public void PlayerAction_TransitionsDirectlyToTimingThenImpact()
        {
            var battle = new BattleSession(BattleConfig.Default);
            battle.BeginPlayerAction();
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.PlayerActionWindup));
            battle.ResolvePlayerAction(250, 100);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.PlayerActionImpact));
            Assert.That(battle.Enemy.CurrentHp, Is.EqualTo(1250));
        }

        [Test]
        public void FullTurn_ReturnsToPlayerCommandThroughRequestedStates()
        {
            var battle = BeginEnemyWindup();
            battle.SubmitReactionInput(0.5f);
            battle.ResolveEnemyImpact(1f);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.EnemyImpact));
            battle.BeginReactionResult();
            battle.BeginEnemyRecovery();
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.EnemyRecovery));
            battle.Advance();
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.CheckBattleResult));
            battle.Advance();
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.PlayerCommand));
        }

        [TestCase(ReactionType.Guard, 0.30f, TimingResult.Success)]
        [TestCase(ReactionType.Guard, 0.85f, TimingResult.Perfect)]
        [TestCase(ReactionType.Guard, 1.05f, TimingResult.Perfect)]
        [TestCase(ReactionType.Guard, 1.10f, TimingResult.Success)]
        [TestCase(ReactionType.Guard, 0.299f, TimingResult.Miss)]
        [TestCase(ReactionType.Dodge, 0.70f, TimingResult.Success)]
        [TestCase(ReactionType.Dodge, 1.10f, TimingResult.Success)]
        [TestCase(ReactionType.Dodge, 0.699f, TimingResult.Miss)]
        [TestCase(ReactionType.Parry, 0.85f, TimingResult.Success)]
        [TestCase(ReactionType.Parry, 0.94f, TimingResult.Perfect)]
        [TestCase(ReactionType.Parry, 1.03f, TimingResult.Perfect)]
        [TestCase(ReactionType.Parry, 1.07f, TimingResult.Success)]
        [TestCase(ReactionType.Parry, 1.071f, TimingResult.Miss)]
        public void DefenseTimingJudge_UsesAsymmetricBoundaries(
            ReactionType reaction,
            float inputTime,
            TimingResult expected)
        {
            var judge = new DefenseTimingJudge(DefenseTimingSettings.Default);
            Assert.That(judge.Judge(reaction, inputTime, 1f), Is.EqualTo(expected));
        }

        [Test]
        public void Guard_SuccessAndPerfectReduceDamageByRequestedAmounts()
        {
            Assert.That(
                DefenseReactionResolver.Resolve(
                    ReactionType.Guard, TimingResult.Success, 200).ReceivedDamage,
                Is.EqualTo(80));
            Assert.That(
                DefenseReactionResolver.Resolve(
                    ReactionType.Guard, TimingResult.Perfect, 200).ReceivedDamage,
                Is.EqualTo(40));
        }

        [Test]
        public void Dodge_OnlySuccessOrPerfectNegatesDamage()
        {
            Assert.That(
                DefenseReactionResolver.Resolve(
                    ReactionType.Dodge, TimingResult.Success, 200).ReceivedDamage,
                Is.Zero);
            Assert.That(
                DefenseReactionResolver.Resolve(
                    ReactionType.Dodge, TimingResult.Miss, 200).ReceivedDamage,
                Is.EqualTo(200));
        }

        [Test]
        public void PerfectParry_NegatesDamageAndCountersForOneHundred()
        {
            ReactionOutcome outcome = DefenseReactionResolver.Resolve(
                ReactionType.Parry, TimingResult.Perfect, 200);
            Assert.That(outcome.ReceivedDamage, Is.Zero);
            Assert.That(outcome.CounterDamage, Is.EqualTo(100));
        }

        [Test]
        public void NoInput_AppliesFullEnemyDamage()
        {
            var battle = BeginEnemyWindup();
            battle.ResolveEnemyImpact(1f);
            Assert.That(battle.Player.CurrentHp, Is.EqualTo(850));
            Assert.That(
                battle.LastReactionOutcome.Value.Timing,
                Is.EqualTo(TimingResult.NoInput));
        }

        [Test]
        public void EnemyAttack_AcceptsOnlyOneReactionInput()
        {
            var battle = BeginEnemyWindup();
            Assert.That(
                battle.SubmitReactionInput(0.5f), Is.True);
            Assert.That(
                battle.SubmitReactionInput(0.95f), Is.False);
            Assert.That(battle.SubmittedReaction, Is.EqualTo(ReactionType.Guard));
            Assert.That(battle.ReactionInputTime, Is.EqualTo(0.5f));
        }

        [Test]
        public void EnemyImpact_AppliesDamageAndEventExactlyOnce()
        {
            var battle = BeginEnemyWindup();
            int eventCount = 0;
            battle.ReactionResult += _ => eventCount++;
            battle.ResolveEnemyImpact(1f);
            int hp = battle.Player.CurrentHp;

            Assert.Throws<InvalidOperationException>(
                () => battle.ResolveEnemyImpact(1f));
            Assert.That(battle.Player.CurrentHp, Is.EqualTo(hp));
            Assert.That(eventCount, Is.EqualTo(1));
        }

        [Test]
        public void SmashSettings_ProvideFixedDamageWithoutTimingMultiplier()
        {
            SmashSkillSettings settings = SmashSkillSettings.Default;
            var battle = new BattleSession(BattleConfig.Default);
            battle.BeginPlayerAction();
            battle.ResolvePlayerAction(
                settings.BaseDamage,
                settings.BreakDamage);

            Assert.That(battle.Enemy.CurrentHp, Is.EqualTo(1250));
            Assert.That(battle.EnemyBreakGauge.CurrentBreak, Is.EqualTo(400));
        }

        [Test]
        public void Parry_AppliesRequestedBreakDamage()
        {
            var success = BeginEnemyWindup(ReactionType.Parry);
            success.SubmitReactionInput(0.85f);
            success.ResolveEnemyImpact(1f);
            Assert.That(success.EnemyBreakGauge.CurrentBreak, Is.EqualTo(420));

            var perfect = BeginEnemyWindup(ReactionType.Parry);
            perfect.SubmitReactionInput(0.95f);
            perfect.ResolveEnemyImpact(1f);
            Assert.That(perfect.EnemyBreakGauge.CurrentBreak, Is.EqualTo(370));
        }

        [Test]
        public void Break_StillCancelsOneEnemyAction()
        {
            var settings = new BreakSettings(30, 30, 100, 50, 100, 130);
            var battle = new BattleSession(BattleConfig.Default, settings);
            battle.ExecutePlayerBasicAttack();
            battle.Advance();
            battle.BeginEnemyTelegraph(TestPattern);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Stagger));
            battle.Advance();
            battle.Advance();
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.PlayerCommand));
        }

        [Test]
        public void StaggeredEnemy_TakesBonusThenRestoresGauge()
        {
            var settings = new BreakSettings(30, 30, 100, 50, 100, 130);
            var battle = new BattleSession(BattleConfig.Default, settings);
            battle.ExecutePlayerBasicAttack();
            battle.Advance();
            battle.BeginEnemyTelegraph(TestPattern);
            battle.Advance();
            battle.Advance();
            int before = battle.Enemy.CurrentHp;
            battle.ExecutePlayerBasicAttack();
            Assert.That(before - battle.Enemy.CurrentHp, Is.EqualTo(130));
            Assert.That(battle.EnemyBreakGauge.CurrentBreak, Is.EqualTo(30));
        }

        [Test]
        public void BattleResult_DetectsVictoryAndDefeat()
        {
            var victory = new BattleSession(new BattleConfig(1000, 100, 100, 150));
            victory.ExecutePlayerBasicAttack();
            victory.Advance();
            victory.BeginEnemyTelegraph(TestPattern);
            Assert.That(victory.Phase, Is.EqualTo(BattlePhase.Victory));

            var defeat = new BattleSession(new BattleConfig(150, 1500, 100, 150));
            defeat.ExecutePlayerBasicAttack();
            defeat.Advance();
            defeat.BeginEnemyTelegraph(TestPattern);
            defeat.CompleteEnemyAttackAnnouncement();
            defeat.ChooseReaction(ReactionType.Guard);
            defeat.BeginEnemyAttackWindup();
            defeat.BeginReactionTiming();
            defeat.ResolveEnemyImpact(1f);
            defeat.BeginReactionResult();
            defeat.BeginEnemyRecovery();
            defeat.Advance();
            defeat.Advance();
            Assert.That(defeat.Phase, Is.EqualTo(BattlePhase.Defeat));
        }

        [Test]
        public void EnemyAnnouncement_RequiresExplicitCompletionBeforeChoice()
        {
            var battle = BeginEnemyAnnouncement();
            Assert.That(battle.Phase,
                Is.EqualTo(BattlePhase.EnemyAttackAnnouncement));
            Assert.That(battle.SubmitReactionInput(0f), Is.False);
            battle.CompleteEnemyAttackAnnouncement();
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.ReactionChoice));
        }

        [Test]
        public void ReactionChoice_WaitsAndLocksFirstSelection()
        {
            var battle = BeginEnemyAnnouncement();
            battle.CompleteEnemyAttackAnnouncement();
            Assert.That(battle.ChooseReaction(ReactionType.Dodge), Is.True);
            Assert.That(battle.SelectedReaction, Is.EqualTo(ReactionType.Dodge));
            Assert.That(battle.ChooseReaction(ReactionType.Parry), Is.False);
            Assert.That(battle.Phase,
                Is.EqualTo(BattlePhase.ReactionChoiceConfirmed));
        }

        [Test]
        public void TimingInput_IsRejectedBeforeReactionTiming()
        {
            var battle = BeginEnemyAnnouncement();
            battle.CompleteEnemyAttackAnnouncement();
            battle.ChooseReaction(ReactionType.Parry);
            Assert.That(battle.SubmitReactionInput(0.5f), Is.False);
            battle.BeginEnemyAttackWindup();
            Assert.That(battle.SubmitReactionInput(0.5f), Is.False);
            battle.BeginReactionTiming();
            Assert.That(battle.SubmitReactionInput(0.95f), Is.True);
            Assert.That(battle.ReactionInputOffset, Is.EqualTo(-0.05f).Within(0.001f));
        }

        [Test]
        public void ImpactResultAndRecovery_AreExplicitSeparateStates()
        {
            var battle = BeginEnemyWindup();
            battle.ResolveEnemyImpact(1f);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.EnemyImpact));
            battle.BeginReactionResult();
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.ReactionResult));
            battle.BeginEnemyRecovery();
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.EnemyRecovery));
        }

        private static BattleSession BeginEnemyWindup(
            ReactionType reaction = ReactionType.Guard)
        {
            var battle = new BattleSession(BattleConfig.Default);
            battle.ExecutePlayerBasicAttack();
            battle.Advance();
            battle.BeginEnemyTelegraph(TestPattern);
            battle.CompleteEnemyAttackAnnouncement();
            battle.ChooseReaction(reaction);
            battle.BeginEnemyAttackWindup();
            battle.BeginReactionTiming();
            return battle;
        }

        private static BattleSession BeginEnemyAnnouncement()
        {
            var battle = new BattleSession(BattleConfig.Default);
            battle.ExecutePlayerBasicAttack();
            battle.Advance();
            battle.BeginEnemyTelegraph(TestPattern);
            return battle;
        }
    }
}
