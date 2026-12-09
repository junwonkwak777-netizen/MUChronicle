using System.Collections;
using System.Linq;
using System.Reflection;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Input;
using MUPrototype.Battle.Presentation;
using MUPrototype.Battle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MUPrototype.Battle.Tests
{
    public sealed class PartyBattlePlayModeTests
    {
        GameObject go;
        PartyBattleController battle;
        PartyBattleHud hud;
        ReactionInputController input;
        [SetUp] public void SetUp()
        {
            go=new GameObject("PartyBattleTest");input=go.AddComponent<ReactionInputController>();
            battle=go.AddComponent<PartyBattleController>();hud=go.AddComponent<PartyBattleHud>();
        }
        [TearDown] public void TearDown(){Object.DestroyImmediate(go);}
        [UnityTest] public IEnumerator StartsWithThreePartyMembersAndFreePlayerSelection()
        {
            yield return null;Assert.That(battle.Party.Units.Count,Is.EqualTo(3));
            Assert.That(battle.CurrentActor,Is.Null);Assert.That(battle.Phase,Is.EqualTo(BattlePhase.PlayerCommand));
            Assert.That(battle.RemainingPlayerActions,Is.EqualTo(3));
        }
        [UnityTest] public IEnumerator BossHpBarShrinksEvenWhenFilledImageHasNoSprite()
        {
            var root=new GameObject("BossStatusTest",typeof(RectTransform),typeof(BossStatusView));root.transform.SetParent(go.transform);
            var hpObject=new GameObject("HP",typeof(RectTransform),typeof(UnityEngine.UI.Image));hpObject.transform.SetParent(root.transform,false);
            var delayedObject=new GameObject("DelayedHP",typeof(RectTransform),typeof(UnityEngine.UI.Image));delayedObject.transform.SetParent(root.transform,false);
            var view=root.GetComponent<BossStatusView>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(BossStatusView).GetField("hpFill",flags).SetValue(view,hpObject.GetComponent<UnityEngine.UI.Image>());
            typeof(BossStatusView).GetField("delayedFill",flags).SetValue(view,delayedObject.GetComponent<UnityEngine.UI.Image>());
            view.SetBossHP(8000,12000,true);yield return new WaitForSecondsRealtime(.4f);
            Assert.That(view.TargetNormalized,Is.EqualTo(2f/3f).Within(.001f));
            Assert.That(hpObject.GetComponent<RectTransform>().anchorMax.x,Is.EqualTo(view.ShownNormalized).Within(.001f));
            Assert.That(hpObject.GetComponent<RectTransform>().anchorMax.x,Is.LessThan(.8f));
        }
        [UnityTest] public IEnumerator CharacterHpBarShrinksWhenCharacterTakesDamage()
        {
            var root=new GameObject("CharacterCardTest",typeof(RectTransform),typeof(BattleCharacterCardView));root.transform.SetParent(go.transform);
            var hpObject=new GameObject("HP",typeof(RectTransform),typeof(UnityEngine.UI.Image));hpObject.transform.SetParent(root.transform,false);
            var view=root.GetComponent<BattleCharacterCardView>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(BattleCharacterCardView).GetField("hpFill",flags).SetValue(view,hpObject.GetComponent<UnityEngine.UI.Image>());
            view.SetHP(1000,1000);view.SetHP(650,1000);yield return new WaitForSecondsRealtime(.5f);
            Assert.That(view.HpNormalized,Is.EqualTo(.65f).Within(.01f));
            Object.DestroyImmediate(root);
        }
        [UnityTest] public IEnumerator ChaosBarTracksNormalizedValueAndReadyStateEnablesButton()
        {
            var root=new GameObject("ChaosGaugeTest",typeof(RectTransform),typeof(UnityEngine.UI.Image),typeof(UnityEngine.UI.Button),typeof(ChaosGaugeView));root.transform.SetParent(go.transform);
            var fillObject=new GameObject("Fill",typeof(RectTransform),typeof(UnityEngine.UI.Image));fillObject.transform.SetParent(root.transform,false);
            var view=root.GetComponent<ChaosGaugeView>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(ChaosGaugeView).GetField("fill",flags).SetValue(view,fillObject.GetComponent<UnityEngine.UI.Image>());
            view.SetValue(.6f);view.SetState(ChaosGaugeView.ChaosGaugeState.Charging);yield return new WaitForSecondsRealtime(.25f);
            Assert.That(view.TargetNormalized,Is.EqualTo(.6f).Within(.001f));
            Assert.That(fillObject.GetComponent<RectTransform>().anchorMax.x,Is.EqualTo(view.ShownNormalized).Within(.001f));
            Assert.That(view.IsButtonInteractable,Is.False);
            bool clicked=false;view.Clicked+=()=>clicked=true;
            view.SetValue(1f);view.SetState(ChaosGaugeView.ChaosGaugeState.Ready);yield return new WaitForSecondsRealtime(.4f);
            Assert.That(view.ShownNormalized,Is.EqualTo(1f).Within(.001f));Assert.That(view.IsButtonInteractable,Is.True);
            root.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Assert.That(clicked,Is.True,"100% 카오스 버튼 터치가 합동 스킬 이벤트로 전달되어야 합니다.");
            view.ResetView();Assert.That(view.TargetNormalized,Is.Zero);Assert.That(view.ShownNormalized,Is.Zero);Assert.That(view.State,Is.EqualTo(ChaosGaugeView.ChaosGaugeState.Empty));Assert.That(view.IsButtonInteractable,Is.False);
            Object.DestroyImmediate(root);
        }
        [UnityTest] public IEnumerator PartyHudHidesSpeedTimeline()
        {
            yield return null;Assert.That(hud.IsPartyHudVisible,Is.True);Assert.That(hud.IsTimelineVisible,Is.False);
            Assert.That(battle.Timeline,Is.Empty);
        }
        [UnityTest] public IEnumerator EveryCharacterHasOwnTwoSkills()
        {
            yield return null;Assert.That(battle.Party.Units.All(x=>x.Skills.Count==2),Is.True);
        }
        [Test] public void CollapseReenactmentRules_UseFixedOrderAndTenPercentEscalation()
        {
            Assert.That(CollapseReenactmentRules.TargetId(0),Is.EqualTo("black_knight"));
            Assert.That(CollapseReenactmentRules.TargetId(1),Is.EqualTo("fairy"));
            Assert.That(CollapseReenactmentRules.TargetId(2),Is.EqualTo("dark_wizard"));
            Assert.That(CollapseReenactmentRules.AttackName(0),Is.EqualTo("붕괴 충격"));
            Assert.That(CollapseReenactmentRules.AttackName(1),Is.EqualTo("낙하 잔해"));
            Assert.That(CollapseReenactmentRules.AttackName(2),Is.EqualTo("봉인 파동"));
            Assert.That(CollapseReenactmentRules.RecommendedReaction(0),Is.EqualTo(ReactionType.Guard));
            Assert.That(CollapseReenactmentRules.RecommendedReaction(1),Is.EqualTo(ReactionType.Dodge));
            Assert.That(CollapseReenactmentRules.RecommendedReaction(2),Is.EqualTo(ReactionType.Parry));
            Assert.That(CollapseReenactmentRules.Damage(0),Is.EqualTo(160));
            Assert.That(CollapseReenactmentRules.Damage(1),Is.EqualTo(176));
            Assert.That(CollapseReenactmentRules.Damage(2),Is.EqualTo(194));
            Assert.That(CollapseReenactmentRules.AmplifiedErosionDamage,Is.EqualTo(45));
        }
        [UnityTest] public IEnumerator CollapseReenactment_TriggersAtTenPercentBossHp()
        {
            yield return null;battle.DebugSetBossHp(150);battle.DebugBeginBossTurn();
            Assert.That(battle.IsCollapseReenactmentActive,Is.True);
            Assert.That(battle.ActivePattern.DisplayName,Does.Contain("붕괴 충격"));
            Assert.That(battle.ReactionTarget.UnitId,Is.EqualTo("black_knight"));
        }
        [UnityTest] public IEnumerator CollapseFailure_AppliesAmplifiedErosionAndOffersNextResponse()
        {
            yield return null;battle.DebugSetBossHp(150);battle.DebugBeginBossTurn();
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(PartyBattleController).GetMethod("ResolveEnemyImpact",flags).Invoke(battle,null);
            typeof(PartyBattleController).GetMethod("FinishAction",flags).Invoke(battle,null);
            Assert.That(battle.Party.Find("black_knight").CurrentHp,Is.EqualTo(1400-160-45));
            Assert.That(battle.Party.Find("dark_wizard").CurrentHp,Is.EqualTo(900-45));
            Assert.That(battle.Party.Find("fairy").CurrentHp,Is.EqualTo(1000-45));
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.EnemyAttackAnnouncement));
            Assert.That(battle.ActivePattern.DisplayName,Does.Contain("낙하 잔해"));
            Assert.That(battle.ReactionTarget.UnitId,Is.EqualTo("fairy"));
        }
        [UnityTest] public IEnumerator CollapseReenactment_TriggersAfterOneErosionBossTurn()
        {
            yield return null;battle.DebugActivateErosion();battle.DebugBeginBossTurn();
            Assert.That(battle.IsCollapseReenactmentActive,Is.False,"침식 직후에는 기존 보스 턴 한 번이 먼저 지나야 합니다.");
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(PartyBattleController).GetMethod("ResolveEnemyImpact",flags).Invoke(battle,null);
            typeof(PartyBattleController).GetMethod("FinishAction",flags).Invoke(battle,null);
            battle.DebugBeginBossTurn();
            Assert.That(battle.IsCollapseReenactmentActive,Is.True);
            Assert.That(battle.ActivePattern.DisplayName,Does.Contain("붕괴 충격"));
        }
        [UnityTest] public IEnumerator ThreeRecommendedResponses_CrackBarrierAndEnterOvercomePhase()
        {
            yield return null;var mage=battle.Party.Find("dark_wizard");var resonanceSkill=mage.Skills.First(x=>x.CooldownTurns>0);mage.StartCooldown(resonanceSkill);
            Assert.That(mage.GetCooldown(resonanceSkill.Id),Is.GreaterThan(0));
            battle.DebugSetBossHp(150);battle.DebugBeginBossTurn();
            ResolveCurrentCollapseResponse(ReactionType.Guard);
            Assert.That(battle.CollapseSuccessfulResponses,Is.EqualTo(1));
            Assert.That(battle.CollapseResponseMessage,Is.EqualTo("GUARD — 붕괴 충격 차단"));
            Assert.That(battle.ActiveWeakPoints.Any(x=>x.weakPointType==WeakPointType.Arm),Is.True);
            FinishCurrentBossAction();
            ResolveCurrentCollapseResponse(ReactionType.Dodge);
            Assert.That(battle.CollapseSuccessfulResponses,Is.EqualTo(2));
            Assert.That(battle.CollapseResponseMessage,Is.EqualTo("EVADE — 붕괴 영역 이탈"));
            FinishCurrentBossAction();
            int breakBefore=battle.BossBreak.CurrentBreak;
            ResolveCurrentCollapseResponse(ReactionType.Parry);
            Assert.That(battle.CollapseSuccessfulResponses,Is.EqualTo(3));
            Assert.That(battle.CollapseResponseMessage,Is.EqualTo("PARRY — 봉인 파동 반전"));
            Assert.That(battle.BossBreak.CurrentBreak,Is.LessThan(breakBefore));
            Assert.That(battle.Trauma.Phase,Is.EqualTo(TraumaPhase.ResonantSeal));
            Assert.That(battle.Trauma.ResourceName,Is.EqualTo("공명"));
            Assert.That(battle.Trauma.Value,Is.EqualTo(100));
            Assert.That(battle.Trauma.TeamSkillLocked,Is.False);
            Assert.That(battle.Trauma.TimingWindowScale,Is.EqualTo(1.25f));
            Assert.That(battle.Trauma.ResonanceTimingBoostAvailable,Is.True);
            Assert.That(mage.GetCooldown(resonanceSkill.Id),Is.Zero,"변화된 공명 스킬은 극복 즉시 사용할 수 있어야 합니다.");
            Assert.That(battle.IsTransformedResonanceSkill(mage,resonanceSkill),Is.True);
            int hpBeforeChoice=battle.Boss.CurrentHp;
            FinishCurrentBossAction();
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.PlayerCommand));
            Assert.That(battle.CurrentActor,Is.Null);
            Assert.That(battle.Boss.CurrentHp,Is.EqualTo(hpBeforeChoice),"변화 스킬은 자동으로 발동하면 안 됩니다.");
            Assert.That(battle.IsResonanceSkillHighlighted(mage,resonanceSkill),Is.True);
            battle.DebugSetChaos100();Assert.That(battle.TeamSkillAvailable,Is.False,"공명 합동기는 보스 브레이크 전에는 잠겨 있어야 합니다.");
            int mageHp=mage.CurrentHp;
            Assert.That(battle.SelectSkill("dark_wizard",resonanceSkill.Id),Is.True);
            Assert.That(battle.IsResonanceSkillHighlighted(mage,resonanceSkill),Is.False);
            typeof(PartyBattleController).GetMethod("ResolvePlayerSkill",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(battle,null);
            Assert.That(battle.Boss.CurrentHp,Is.EqualTo(1));
            Assert.That(battle.Boss.IsAlive,Is.True,"공명하는 흑염은 보스를 직접 처치하지 않아야 합니다.");
            Assert.That(battle.BossBreak.IsBroken,Is.True);
            Assert.That(battle.Chaos.IsFull,Is.True);
            Assert.That(mage.CurrentHp,Is.EqualTo(mageHp),"공명 스킬에는 자신의 체력 소모가 없어야 합니다.");
            FinishCurrentBossAction();
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.PlayerCommand));
            Assert.That(battle.TeamSkillAvailable,Is.True);
            Assert.That(battle.TeamSkillDisplayName,Is.EqualTo("삼중 봉인진 — 운명의 공명"));
            Assert.That(battle.StartTeamSkill(),Is.True,"최종 합동기는 자동 발동하지 않고 버튼 입력으로 시작해야 합니다.");
            typeof(PartyBattleController).GetMethod("ResolveTeamSkill",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(battle,null);
            Assert.That(battle.Boss.IsAlive,Is.False);
            Assert.That(battle.FinalResonanceCompleted,Is.True);
            Assert.That(battle.ResonanceSkillPermanentlyUnlocked,Is.True);
        }

        void ResolveCurrentCollapseResponse(ReactionType reaction)
        {
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(PartyBattleController).GetField("selectedReaction",flags).SetValue(battle,reaction);
            typeof(PartyBattleController).GetField("reactionInputTime",flags).SetValue(battle,(float?)battle.ActivePattern.ImpactTime);
            typeof(PartyBattleController).GetMethod("ResolveEnemyImpact",flags).Invoke(battle,null);
        }
        void FinishCurrentBossAction()=>typeof(PartyBattleController).GetMethod("FinishAction",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(battle,null);

        [Test] public void ResonanceTimingBoost_IsAvailableForExactlyOneJudgement()
        {
            var trauma=new TraumaCombatState();trauma.Reset();trauma.ActivateErosion();
            Assert.That(trauma.TryOvercomeCollapse(3),Is.True);
            Assert.That(trauma.TimingPenaltyActive,Is.False);
            Assert.That(trauma.ResonanceTimingBoostAvailable,Is.True);
            Assert.That(trauma.ConsumeResonanceTimingBoost(),Is.True);
            Assert.That(trauma.ResonanceTimingBoostAvailable,Is.False);
            Assert.That(trauma.TimingWindowScale,Is.EqualTo(1f));
            Assert.That(trauma.ConsumeResonanceTimingBoost(),Is.False);
        }
        [UnityTest] public IEnumerator PlayerActionMarksOnlySelectedCharacterComplete()
        {
            int before=battle.Boss.CurrentHp;Assert.That(battle.SelectSkill("fairy","piercing_arrow"),Is.True);
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(battle.Boss.CurrentHp,Is.EqualTo(before-210));Assert.That(battle.CurrentActor,Is.Null);
            Assert.That(battle.HasActed("fairy"),Is.True);Assert.That(battle.CanCharacterAct("fairy"),Is.False);
        }
        [UnityTest] public IEnumerator PlayerActionDoesNotForceBossTurn()
        {
            battle.SelectSkill("piercing_arrow");yield return new WaitForSecondsRealtime(.7f);
            Assert.That(battle.CurrentActor,Is.Null);Assert.That(battle.RemainingPlayerActions,Is.EqualTo(2));
        }
        [UnityTest] public IEnumerator RightLeftCenterOrderAllowsEachCharacterExactlyOnceThenBoss()
        {
            Assert.That(battle.SelectSkill("fairy","piercing_arrow"),Is.True);yield return new WaitForSecondsRealtime(.7f);
            Assert.That(battle.SelectSkill("fairy","heal"),Is.False,"같은 캐릭터는 한 라운드에 두 번 행동할 수 없다.");
            Assert.That(battle.SelectSkill("black_knight","smash"),Is.True);yield return new WaitForSecondsRealtime(.7f);
            Assert.That(battle.SelectSkill("dark_wizard","lightning"),Is.True);yield return new WaitForSecondsRealtime(.7f);
            Assert.That(battle.CurrentActor,Is.SameAs(battle.Boss));
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.EnemyAttackAnnouncement));
        }
        [UnityTest] public IEnumerator PendingParryBreakStaggersThenResumesBossAttackInsteadOfStartingPlayersAgain()
        {
            battle.DebugBreakBoss();
            Assert.That(battle.SelectSkill("fairy","piercing_arrow"),Is.True);yield return new WaitForSecondsRealtime(.7f);
            Assert.That(battle.SelectSkill("black_knight","smash"),Is.True);yield return new WaitForSecondsRealtime(.7f);
            Assert.That(battle.SelectSkill("dark_wizard","lightning"),Is.True);yield return new WaitForSecondsRealtime(.7f);
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.Stagger));
            yield return new WaitForSecondsRealtime(.85f);
            Assert.That(battle.CurrentActor,Is.SameAs(battle.Boss));
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.EnemyAttackAnnouncement));
            Assert.That(battle.RemainingPlayerActions,Is.Zero);
        }
        [UnityTest] public IEnumerator BossTurnLocksTargetAndSeparatesChoiceFromTiming()
        {
            battle.SelectSkill("piercing_arrow");yield return new WaitForSecondsRealtime(.7f);
            battle.SelectSkill("smash");yield return new WaitForSecondsRealtime(.7f);
            battle.SelectSkill("lightning");yield return new WaitForSecondsRealtime(.7f);
            Assert.That(battle.CurrentActor,Is.SameAs(battle.Boss));var target=battle.ReactionTarget;
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.EnemyAttackAnnouncement));
            yield return new WaitForSecondsRealtime(1.25f);Assert.That(battle.Phase,Is.EqualTo(BattlePhase.ReactionChoice));
            Assert.That(battle.ReactionTarget,Is.SameAs(target));Assert.That(input.HasActiveHandler,Is.False);
            battle.ChooseReaction(ReactionType.Parry);Assert.That(battle.Phase,Is.EqualTo(BattlePhase.ReactionChoiceConfirmed));
            Assert.That(input.HasActiveHandler,Is.False);
        }
        [UnityTest] public IEnumerator ReactionTimingUsesCommonPointerOnce()
        {
            yield return ReachReactionChoice();
            Assert.That(battle.ChooseReaction(ReactionType.Parry),Is.True);
            Assert.That(battle.InputOffset.HasValue,Is.False);
            yield return new WaitForSecondsRealtime(.55f);yield return null;
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.ReactionTiming));
            float position=battle.TimingNormalizedPosition;
            Assert.That(battle.SubmitTimingInput(),Is.True);Assert.That(battle.InputOffset.HasValue,Is.True);
            float offset=battle.InputOffset.Value;Assert.That(battle.SubmitTimingInput(),Is.False);
            Assert.That(battle.InputOffset,Is.EqualTo(offset));Assert.That(battle.TimingNormalizedPosition,Is.GreaterThanOrEqualTo(position));
        }
        [UnityTest] public IEnumerator ChaosMaxEnablesTeamSkillOnlyAtPlayerCommand()
        {
            battle.DebugSetChaos100();yield return null;
            Assert.That(battle.Chaos.Current,Is.EqualTo(100));Assert.That(battle.TeamSkillAvailable,Is.True);
            Assert.That(battle.StartTeamSkill(),Is.True);Assert.That(battle.Chaos.Current,Is.Zero);
            Assert.That(battle.StartTeamSkill(),Is.False);
        }
        [UnityTest] public IEnumerator TeamSkillAppliesDamageAndBreakOnceThenReturnsToSelection()
        {
            battle.DebugSetChaos100();int hp=battle.Boss.CurrentHp;int br=battle.BossBreak.CurrentBreak;
            DamageResult applied=default;int events=0;battle.DamageApplied+=result=>{applied=result;events++;};
            battle.StartTeamSkill();yield return new WaitForSecondsRealtime(.65f);
            Assert.That(battle.Boss.CurrentHp,Is.EqualTo(Mathf.Max(0,hp-1000)));
            Assert.That(battle.BossBreak.CurrentBreak,Is.EqualTo(Mathf.Max(0,br-300)));
            Assert.That(events,Is.EqualTo(1));Assert.That(applied.isChaosCombo,Is.True);
            Assert.That(applied.remainingHP,Is.EqualTo(battle.Boss.CurrentHp));
        }
        [UnityTest] public IEnumerator NormalSkillsCanKillBossBelowTwoHundredFiftyHpAndRestartRestoresBattle()
        {
            battle.DebugSetChaos100();Assert.That(battle.StartTeamSkill(),Is.True);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.PlayerCommand));
            Assert.That(battle.Boss.CurrentHp,Is.EqualTo(500));
            Assert.That(battle.SelectSkill("black_knight","smash"),Is.True);
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.That(battle.Boss.CurrentHp,Is.EqualTo(250));
            Assert.That(battle.SelectSkill("dark_wizard","meteor"),Is.True);
            yield return new WaitForSecondsRealtime(1.1f);
            Assert.That(battle.Boss.CurrentHp,Is.Zero,"HP 250 이하에서도 일반 공격 피해가 적용되어야 합니다.");
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.Victory));

            battle.RestartBattle();yield return null;
            Assert.That(battle.Boss.CurrentHp,Is.EqualTo(battle.Boss.MaxHp));
            Assert.That(battle.Party.Units.All(x=>x.CurrentHp==x.MaxHp),Is.True);
            Assert.That(battle.Chaos.Current,Is.Zero);
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.PlayerCommand));
            Assert.That(battle.CurrentActor,Is.Null);
        }
        [UnityTest] public IEnumerator RestartResetsSchedulerChaosAndEventsState()
        {
            battle.DebugAddChaos25();battle.DebugCreateWeakPoint(ReactionType.Parry);battle.RestartBattle();yield return null;
            Assert.That(battle.Chaos.Current,Is.Zero);Assert.That(battle.CurrentActor,Is.Null);
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.PlayerCommand));
            Assert.That(battle.ActiveWeakPoints,Is.Empty);
        }
        [UnityTest] public IEnumerator RestartThenSingleParry_DoesNotRestorePreviousFullChaos()
        {
            battle.DebugSetChaos100();battle.RestartBattle();yield return null;
            Assert.That(battle.Chaos.Current,Is.Zero);Assert.That(battle.FinalResonanceCompleted,Is.False);
            Assert.That(battle.Trauma.Phase,Is.EqualTo(TraumaPhase.FearOfTheSeal));
            var mage=battle.Party.Find("dark_wizard");var strong=mage.Skills.First(x=>x.CooldownTurns>0);
            Assert.That(battle.IsTransformedResonanceSkill(mage,strong),Is.False);
            battle.DebugBeginBossTurn();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            typeof(PartyBattleController).GetField("selectedReaction",flags).SetValue(battle,ReactionType.Parry);
            typeof(PartyBattleController).GetField("reactionInputTime",flags).SetValue(battle,(float?)battle.ActivePattern.ImpactTime);
            typeof(PartyBattleController).GetMethod("ResolveEnemyImpact",flags).Invoke(battle,null);
            Assert.That(battle.Chaos.Current,Is.EqualTo(10));
            Assert.That(battle.Chaos.IsFull,Is.False);
        }
        [UnityTest] public IEnumerator ConsecutiveSameReactionsRefreshOneWeakPoint()
        {
            battle.DebugCreateWeakPoint(ReactionType.Parry);battle.DebugCreateWeakPoint(ReactionType.Parry);battle.DebugCreateWeakPoint(ReactionType.Parry);yield return null;
            Assert.That(battle.ActiveWeakPoints.Count,Is.EqualTo(1));
            Assert.That(battle.ActiveWeakPoints[0].stackCount,Is.EqualTo(3));
            Assert.That(battle.ActiveWeakPoints[0].remainingTurns,Is.EqualTo(2));
            Assert.That(battle.ActiveWeakPoints[0].targetId,Is.EqualTo("boss"));
            Assert.That(battle.ActiveWeakPoints[0].instanceId,Is.EqualTo("boss:core"));
            string selected=battle.ActiveWeakPoints[0].instanceId;
            Assert.That(battle.SelectWeakPoint(selected),Is.True);
            Assert.That(battle.SelectedWeakPointInstanceId,Is.EqualTo(selected));
        }
        [UnityTest] public IEnumerator ExposedWeakPointAutomaticallyAddsTwentyFivePercentDamage()
        {
            battle.DebugCreateWeakPoint(ReactionType.Parry);yield return null;
            int before=battle.Boss.CurrentHp;
            Assert.That(battle.SelectSkill("fairy","piercing_arrow"),Is.True);yield return new WaitForSecondsRealtime(.7f);
            Assert.That(before-battle.Boss.CurrentHp,Is.EqualTo(Mathf.RoundToInt(210*1.25f)));
        }
        [UnityTest] public IEnumerator DifferentWeakPointsCoexistAndRestartClearsStatus()
        {
            battle.DebugCreateWeakPoint(ReactionType.Parry);battle.DebugCreateWeakPoint(ReactionType.Dodge);yield return null;
            Assert.That(battle.ActiveWeakPoints.Count,Is.EqualTo(2));
            Assert.That(battle.ActiveWeakPoints.Select(x=>x.instanceId),Is.EquivalentTo(new[]{"boss:core","boss:side"}));
            battle.RestartBattle();yield return null;Assert.That(battle.ActiveWeakPoints,Is.Empty);
        }
        [UnityTest] public IEnumerator WeakPointMarkersUseCenterRightLeftOrderAndRestartClearsThem()
        {
            var overlay=go.AddComponent<ReactionPointOverlayView>();
            Assert.That(overlay.CalculateMarkerOffset("core",0,3),Is.EqualTo(Vector2.zero));
            Assert.That(overlay.CalculateMarkerOffset("core",1,3),Is.EqualTo(new Vector2(64,0)));
            Assert.That(overlay.CalculateMarkerOffset("core",2,3),Is.EqualTo(new Vector2(-64,0)));
            battle.DebugCreateWeakPoint(ReactionType.Parry);battle.DebugCreateWeakPoint(ReactionType.Parry);
            Assert.That(battle.ActiveWeakPoints.Count,Is.EqualTo(1));
            battle.RestartBattle();yield return null;
            Assert.That(battle.ActiveWeakPoints,Is.Empty);
            Assert.That(battle.SelectedWeakPointInstanceId,Is.Null);
        }
        [Test] public void TraumaThresholdsLockAndSuccessfulReenactmentTransforms()
        {
            var trauma=new TraumaCombatState();trauma.Reset();
            Assert.That(trauma.AddErosion(60),Is.EqualTo(60));
            Assert.That(trauma.TimingPenaltyActive,Is.True);
            Assert.That(trauma.TimingWindowScale,Is.EqualTo(.8f));
            trauma.AddErosion(40);
            Assert.That(trauma.ExecutionMarkActive,Is.True);
            Assert.That(trauma.TeamSkillLocked,Is.True);
            Assert.That(trauma.SupportLocked,Is.True);
            Assert.That(trauma.TryTransform(true),Is.False,"보호 선택 없이는 변화하지 않아야 한다.");
            Assert.That(trauma.ProtectMarkedAlly(),Is.True);
            Assert.That(trauma.TryTransform(true),Is.True);
            Assert.That(trauma.Phase,Is.EqualTo(TraumaPhase.ResonantSeal));
            Assert.That(trauma.Value,Is.EqualTo(100),"침식 수치는 같은 양의 공명으로 보존해야 한다.");
            Assert.That(trauma.TeamSkillLocked,Is.False);
            Assert.That(trauma.SkillName,Is.EqualTo("공명 수호진"));
        }
        [Test] public void TraumaFailedParryDoesNotTransformAndResetClearsEverything()
        {
            var trauma=new TraumaCombatState();trauma.Reset();trauma.AddErosion(100);trauma.ProtectMarkedAlly();
            Assert.That(trauma.TryTransform(false),Is.False);
            Assert.That(trauma.Phase,Is.EqualTo(TraumaPhase.FearOfTheSeal));
            trauma.Reset();
            Assert.That(trauma.Value,Is.Zero);Assert.That(trauma.ExecutionMarkActive,Is.False);
            Assert.That(trauma.ProtectedMarkedAlly,Is.False);Assert.That(trauma.TeamSkillLocked,Is.False);
        }
        [UnityTest] public IEnumerator DodgeOnlyBossSkillMissDamagesEntirePartyAndExposesNoWeakPoint()
        {
            int cutsceneRequests=0;battle.TraumaCutsceneRequested+=()=>cutsceneRequests++;
            battle.DebugSetNextPatternIndex(1);
            yield return ReachReactionChoice();
            Assert.That(battle.ActivePattern.PatternId,Is.EqualTo("ground_shockwave"));
            Assert.That(battle.ActivePattern.AllowedReactions,Is.EqualTo(PlayerReactionOptions.Dodge));
            Assert.That(battle.ChooseReaction(ReactionType.Parry),Is.False,"회피 전용 스킬은 패링할 수 없어야 합니다.");
            Assert.That(battle.ChooseReaction(ReactionType.Dodge),Is.True);
            float timeout=Time.realtimeSinceStartup+2f;
            while(battle.Phase!=BattlePhase.ReactionTiming&&Time.realtimeSinceStartup<timeout)yield return null;
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.ReactionTiming));
            var before=battle.Party.Units.ToDictionary(x=>x.UnitId,x=>x.CurrentHp);
            Assert.That(battle.DebugInjectOffset(10f),Is.True);
            yield return new WaitForSecondsRealtime(2.1f);
            Assert.That(battle.LastReaction.HasValue,Is.True);Assert.That(battle.LastReaction.Value.Timing,Is.EqualTo(TimingResult.Miss));
            Assert.That(battle.Party.Units.All(x=>x.CurrentHp<before[x.UnitId]),Is.True,"회피 실패 시 모든 캐릭터가 피해를 받아야 합니다.");
            Assert.That(battle.ActiveWeakPoints,Is.Empty,"반응 실패 시 약점이 노출되면 안 됩니다.");
            Assert.That(cutsceneRequests,Is.EqualTo(1));Assert.That(battle.IsTraumaCutscenePaused,Is.True);
            battle.CompleteTraumaCutscene();Assert.That(battle.IsTraumaCutscenePaused,Is.False);
        }
        IEnumerator ReachReactionTiming()
        {
            battle.SelectSkill("piercing_arrow");yield return new WaitForSecondsRealtime(.7f);
            battle.SelectSkill("smash");yield return new WaitForSecondsRealtime(.7f);
            battle.SelectSkill("lightning");yield return new WaitForSecondsRealtime(.7f);
            yield return new WaitForSecondsRealtime(1.25f);battle.ChooseReaction(ReactionType.Parry);
            yield return new WaitForSecondsRealtime(.55f);yield return null;
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.ReactionTiming));
        }
        IEnumerator ReachReactionChoice()
        {
            battle.SelectSkill("piercing_arrow");yield return new WaitForSecondsRealtime(.7f);
            battle.SelectSkill("smash");yield return new WaitForSecondsRealtime(.7f);
            battle.SelectSkill("lightning");yield return new WaitForSecondsRealtime(.7f);
            yield return new WaitForSecondsRealtime(1.25f);
            Assert.That(battle.Phase,Is.EqualTo(BattlePhase.ReactionChoice));
        }
    }
}
