using System.Collections;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Input;
using MUPrototype.Battle.Presentation;
using MUPrototype.Battle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MUPrototype.Tests.PlayMode
{
    public sealed class BattleFlowPlayModeTests
    {
        [UnityTest]
        public IEnumerator PlayerCommand_ShowsOnlySmash()
        {
            Rig rig = CreateRig();
            yield return null;
            Assert.That(rig.SmashUi.IsSmashButtonVisible, Is.True);
            Assert.That(rig.SmashUi.IsAttackTimingGaugeVisible, Is.False);
            Assert.That(rig.ReactionUi.IsReactionGaugeVisible, Is.False);
            Assert.That(rig.ReactionUi.AreReactionButtonsVisible, Is.False);
            Assert.That(rig.ReactionUi.IsTapNowVisible, Is.False);
            rig.Dispose();
        }

        [UnityTest]
        public IEnumerator Smash_AppliesFixedDamageOnceWithoutTimingInput()
        {
            Rig rig = CreateRig();
            yield return null;
            int hp = rig.Battle.Session.Enemy.CurrentHp;
            rig.Smash.SelectSmash();
            Assert.That(rig.Battle.Session.Phase,
                Is.EqualTo(BattlePhase.PlayerActionWindup));
            Assert.That(rig.Smash.UsesAttackTimingInput, Is.False);
            Assert.That(rig.SmashUi.IsAttackTimingGaugeVisible, Is.False);

            rig.Smash.ApplyImpactOnce();
            rig.Smash.ApplyImpactOnce();
            Assert.That(hp - rig.Battle.Session.Enemy.CurrentHp, Is.EqualTo(250));
            Assert.That(rig.Battle.Session.EnemyBreakGauge.CurrentBreak,
                Is.EqualTo(400));
            rig.Dispose();
        }

        [UnityTest]
        public IEnumerator ChoiceAndTiming_AreSeparatedAndInputIsSingle()
        {
            Rig rig = CreateRig();
            yield return null;
            EnterReactionChoice(rig.Battle.Session);
            Assert.That(rig.ReactionUi.AreReactionButtonsVisible, Is.True);
            Assert.That(rig.ReactionUi.IsReactionGaugeVisible, Is.False);
            Assert.That(rig.Battle.ChooseReaction(ReactionType.Guard), Is.True);
            Assert.That(rig.Battle.Session.Phase,
                Is.EqualTo(BattlePhase.ReactionChoiceConfirmed));
            Assert.That(rig.Battle.ChooseReaction(ReactionType.Parry), Is.False);
            rig.Battle.Session.BeginEnemyAttackWindup();
            rig.Battle.Session.BeginReactionTiming();
            Assert.That(rig.ReactionUi.IsReactionGaugeVisible, Is.True);
            Assert.That(rig.ReactionUi.AreReactionButtonsVisible, Is.False);
            rig.Input.DispatchPointerDown();
            rig.Input.DispatchPointerDown();
            Assert.That(rig.Battle.Session.SelectedReaction,
                Is.EqualTo(ReactionType.Guard));
            Assert.That(rig.Battle.Session.HasReactionInput, Is.True);
            rig.Dispose();
        }

        [UnityTest]
        public IEnumerator EnemyImpact_AppliesResultOnceAndRecoveryHidesInputs()
        {
            Rig rig = CreateRig();
            yield return null;
            EnterReactionChoice(rig.Battle.Session);
            rig.Battle.Session.ChooseReaction(ReactionType.Guard);
            rig.Battle.Session.BeginEnemyAttackWindup();
            rig.Battle.Session.BeginReactionTiming();
            int hp = rig.Battle.Session.Player.CurrentHp;
            Assert.That(rig.Battle.Session.Player.CurrentHp, Is.EqualTo(hp));
            rig.Battle.Session.ResolveEnemyImpact(1f);
            int after = rig.Battle.Session.Player.CurrentHp;
            Assert.Throws<System.InvalidOperationException>(
                () => rig.Battle.Session.ResolveEnemyImpact(1f));
            Assert.That(after, Is.LessThan(hp));
            rig.Battle.Session.BeginReactionResult();
            rig.Battle.Session.BeginEnemyRecovery();
            Assert.That(rig.ReactionUi.IsReactionGaugeVisible, Is.False);
            Assert.That(rig.SmashUi.IsSmashButtonVisible, Is.False);
            rig.Dispose();
        }

        private static void EnterReactionChoice(BattleSession session)
        {
            session.ExecutePlayerBasicAttack();
            session.Advance();
            session.BeginEnemyTelegraph(TestPattern);
            session.CompleteEnemyAttackAnnouncement();
        }

        private static EnemyAttackPattern TestPattern =>
            new EnemyAttackPattern(
                "play", "Play Attack", 150, 1f, 0.1f, 1,
                PlayerReactionOptions.Guard |
                PlayerReactionOptions.Dodge |
                PlayerReactionOptions.Parry,
                10);

        private static Rig CreateRig()
        {
            var go = new GameObject("BattleFlowTestRig");
            var input = go.AddComponent<ReactionInputController>();
            var battle = go.AddComponent<ReactionBattleController>();
            var smash = go.AddComponent<BlackKnightSmashController>();
            var reactionUi = go.AddComponent<ReactionHudPresenter>();
            var smashUi = go.AddComponent<BlackKnightSmashPresenter>();
            return new Rig(go, input, battle, smash, reactionUi, smashUi);
        }

        private sealed class Rig
        {
            public Rig(
                GameObject gameObject,
                ReactionInputController input,
                ReactionBattleController battle,
                BlackKnightSmashController smash,
                ReactionHudPresenter reactionUi,
                BlackKnightSmashPresenter smashUi)
            {
                GameObject = gameObject;
                Input = input;
                Battle = battle;
                Smash = smash;
                ReactionUi = reactionUi;
                SmashUi = smashUi;
            }

            public GameObject GameObject { get; }
            public ReactionInputController Input { get; }
            public ReactionBattleController Battle { get; }
            public BlackKnightSmashController Smash { get; }
            public ReactionHudPresenter ReactionUi { get; }
            public BlackKnightSmashPresenter SmashUi { get; }

            public void Dispose() => Object.Destroy(GameObject);
        }
    }
}
