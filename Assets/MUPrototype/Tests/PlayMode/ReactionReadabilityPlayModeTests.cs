using System.Collections;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Input;
using MUPrototype.Battle.Presentation;
using MUPrototype.Battle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MUPrototype.Battle.Tests
{
    public sealed class ReactionReadabilityPlayModeTests
    {
        GameObject go;PartyBattleController battle;PartyBattleHud hud;ReactionInputController input;
        [SetUp] public void SetUp(){go=new GameObject("ReadabilityRig");input=go.AddComponent<ReactionInputController>();
            battle=go.AddComponent<PartyBattleController>();hud=go.AddComponent<PartyBattleHud>();}
        [TearDown] public void TearDown(){Object.DestroyImmediate(go);}
        [UnityTest] public IEnumerator Gauge_IsHiddenInChoiceAndVisibleOnlyInTimingFlow()
        {yield return ReachChoice();Assert.That(hud.IsReactionGaugeVisible,Is.False);battle.ChooseReaction(ReactionType.Guard);
            yield return new WaitForSecondsRealtime(.55f);Assert.That(hud.IsReactionGaugeVisible,Is.True);}
        [UnityTest] public IEnumerator LargeTapPanelRemoved_AndImpactCursorDistinct()
        {yield return null;Assert.That(hud.HasLargeTapPanel,Is.False);Assert.That(hud.AreImpactAndCursorDistinct,Is.True);}
        [UnityTest] public IEnumerator GaugeZones_AreMappedFromActivePattern()
        {yield return ReachTiming(ReactionType.Parry);var expected=ReactionGaugeMapping.Map(battle.ActivePattern,ReactionType.Parry,battle.EnemyTimelineElapsed);
            Assert.That(battle.GaugeLayout.SuccessStart,Is.EqualTo(expected.SuccessStart).Within(.0001));
            Assert.That(battle.GaugeLayout.PerfectEnd,Is.EqualTo(expected.PerfectEnd).Within(.0001));}
        [UnityTest] public IEnumerator InputMarkerFreezesWhileEnemyTimelineContinues()
        {yield return ReachTiming(ReactionType.Dodge);yield return null;input.DispatchPointerDown();
            Assert.That(hud.IsInputMarkerVisible,Is.True);float marker=battle.GaugeCursorNormalizedPosition;float timeline=battle.EnemyTimelineElapsed;
            yield return new WaitForSecondsRealtime(.1f);Assert.That(battle.GaugeCursorNormalizedPosition,Is.EqualTo(marker).Within(.0001));
            Assert.That(battle.EnemyTimelineElapsed,Is.GreaterThan(timeline));}
        [UnityTest] public IEnumerator ResultFormatterClearlyMarksEarlyFailure()
        {yield return null;var text=ReactionResultFormatter.Format(ReactionType.Parry,TimingGrade.TooEarly);
            Assert.That(text.Title,Is.EqualTo("패링 실패"));Assert.That(text.Reason,Is.EqualTo("너무 빠름"));}
        [UnityTest] public IEnumerator RestartClearsInputAndSession()
        {yield return ReachTiming(ReactionType.Guard);yield return null;input.DispatchPointerDown();Assert.That(battle.InputNormalizedPosition.HasValue,Is.True);
            battle.RestartBattle();Assert.That(battle.InputNormalizedPosition.HasValue,Is.False);Assert.That(battle.InputSessionId,Is.Zero);}
        IEnumerator ReachChoice()
        {battle.SelectSkill("piercing_arrow");yield return new WaitForSecondsRealtime(.7f);battle.SelectSkill("smash");
            yield return new WaitForSecondsRealtime(.7f);battle.SelectSkill("lightning");yield return new WaitForSecondsRealtime(.7f);yield return new WaitForSecondsRealtime(1.25f);
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.ReactionChoice));}
        IEnumerator ReachTiming(ReactionType type)
        {yield return ReachChoice();battle.ChooseReaction(type);yield return new WaitForSecondsRealtime(.55f);yield return null;
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.ReactionTiming));}
    }
}
