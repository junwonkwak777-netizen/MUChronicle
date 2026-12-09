using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Runtime;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace MUPrototype.Battle.Presentation
{
    public sealed class BattleHUDView : MonoBehaviour
    {
        [Header("PPT layout roots")]
        [SerializeField] GameObject battleOverlay, reactionChoicePanel, reactionTimerPanel, supportPanel, partyPanel, controlPanel, guideBar, resultPanel;
        [SerializeField] ReactionChoiceView reactionChoice;
        [SerializeField] ReactionTimerView reactionTimer;
        [SerializeField] SupportSlotView supportSlot;
        [SerializeField] AutoBattleToggleView autoToggle;
        [SerializeField] ChaosGaugeView chaosGauge;
        [SerializeField] BattleGuideBarView battleGuide;
        [SerializeField] RectTransform partyContainer;
        [SerializeField] BattleCharacterCardView characterCardPrefab;
        [SerializeField] TMP_Text resultText;
        [SerializeField] BossAttackTelegraphView attackTelegraph;
        [SerializeField] ReactionToastView reactionToast;
        [SerializeField] ReactionPointOverlayView reactionPointOverlay;
        [SerializeField] CanvasGroup hudCanvasGroup;
        [SerializeField] Sprite blackKnightPortrait, darkWizardPortrait, fairyPortrait, bossPortrait, supportPortrait, supportSkillIcon;
        [SerializeField] Sprite[] activeSkillIcons;
        [SerializeField] BossStatusView bossStatus;
        [SerializeField] ReactionTimingBarView timingBar;
        [SerializeField] BattleResultOverlayView resultOverlay;
        [SerializeField] CombatNumberView combatNumbers;
        [SerializeField] SkillTimingView skillTiming;
        [SerializeField] ReactionToastView weaknessNotification;
        [SerializeField] BreakGaugeView breakGauge;
        [SerializeField] VideoClip traumaCutscene;
        readonly Queue<ActiveWeakPointExposure> weaknessNotifications=new Queue<ActiveWeakPointExposure>();
        [Header("Existing battle adapter")]
        [SerializeField] PartyBattleController controllerReference;
        [SerializeField] bool bindExistingBattle = true;
        readonly Dictionary<string, BattleCharacterCardView> cards = new Dictionary<string, BattleCharacterCardView>();
        PartyBattleController battle;
        BattleUIState state;
        bool wired,resultShown,reactionChoiceFadingOut,enemyTurnAnnounced,bossAttackStarted,resonanceDialogueShown;
        CanvasGroup reactionChoiceGroup;Tween reactionChoiceTween;

        public event Action<string, int> ActiveSkillClicked;
        public event Action<string> CharacterCardClicked;
        public event Action<ReactionType> ReactionSelected;
        public event Action SupportClicked;
        public event Action<bool> AutoBattleChanged;
        public event Action<string> PassiveTooltipRequested;
        public event Action<string> ReactionPointClicked;
        public event Action<ReactionOutcome> OnReactionSuccess;
        public event Action OnGuardSuccess, OnEvadeSuccess, OnParrySuccess, OnPerfectParry, OnReactionFailed;
        public event Action BattleResultRequested;
        public bool IsPrefabBound => battle != null;
        public bool IsReactionTimingVisible => reactionTimerPanel && reactionTimerPanel.activeSelf;
        public bool IsReactionChoiceVisible => reactionChoicePanel && reactionChoicePanel.activeSelf;
        public bool IsResultVisible => resultPanel && resultPanel.activeSelf;
        public bool IsCommandVisible => partyPanel && partyPanel.activeSelf && state == BattleUIState.PlayerTurn;

        void Awake()
        {
            WireEvents();
            if(supportSlot) supportSlot.SetData(new SupportBattleUIData{DisplayName="지원 캐릭터",Portrait=supportPortrait,SkillIcon=supportSkillIcon,CooldownText="READY"});
            if (bindExistingBattle && controllerReference) Bind(controllerReference);
        }
        void OnDestroy() { reactionChoiceTween?.Kill();if (battle != null) { UnbindSkillTiming();battle.NotificationQueue.Started-=HandleNotification;battle.WeakPointExposed-=HandleWeakPointExposed; battle.PhaseChanged -= OnPhaseChanged; battle.ReactionResolved -= HandleReactionResolved; battle.AutoBattleChanged -= SetAutoBattle; battle.ReactionTimingSubmitted -= HandleTimingSubmitted; battle.WeakPointsChanged -= RefreshWeakPoints; battle.DamageApplied-=HandleDamageApplied;battle.ResonanceSkillResolved-=HandleResonanceSkillResolved; } if(chaosGauge)chaosGauge.Clicked-=StartChaosCombo; }
        void Update()
        {
            if(battle==null)return;
            RefreshFromExistingBattle();FlushWeaknessNotification();
            bool ended=battle.Phase==BattlePhase.Victory||battle.Phase==BattlePhase.Defeat;
            float delay=battle.Phase==BattlePhase.Victory?battle.VictoryPresentationDelay:battle.DefeatPresentationDelay;
            if(ended&&!resultShown&&battle.PhaseElapsed>=delay){resultShown=true;ShowBattleResult(battle.Phase==BattlePhase.Victory);}
        }
        void WireEvents()
        {
            if (wired) return; wired = true;
            if (reactionChoice) reactionChoice.Selected += HandleReaction;
            if (supportSlot) supportSlot.Clicked += () => SupportClicked?.Invoke();
            if (autoToggle) autoToggle.Changed += value => { AutoBattleChanged?.Invoke(value); if (battle) battle.SetAutoBattle(value); };
            if (reactionPointOverlay) reactionPointOverlay.PointClicked += HandleWeakPointClicked;
            if (resultOverlay) resultOverlay.RestartRequested += RestartBattle;
            if (timingBar) timingBar.SubmitRequested += SubmitTimingInput;
            if (chaosGauge) chaosGauge.Clicked += StartChaosCombo;
        }
        public void Bind(PartyBattleController controller)
        {
            if (battle != null) { UnbindSkillTiming();battle.NotificationQueue.Started-=HandleNotification;battle.WeakPointExposed-=HandleWeakPointExposed; battle.PhaseChanged -= OnPhaseChanged; battle.ReactionResolved -= HandleReactionResolved; battle.AutoBattleChanged -= SetAutoBattle; battle.ReactionTimingSubmitted -= HandleTimingSubmitted; battle.WeakPointsChanged -= RefreshWeakPoints; battle.DamageApplied-=HandleDamageApplied;battle.ResonanceSkillResolved-=HandleResonanceSkillResolved; }
            battle = controller;
            if (battle == null) return;
            if (!combatNumbers) combatNumbers = CreateCombatNumberView();
            combatNumbers.Configure(controller.GetComponent<PartyBattlePresentation>());
            battle.PhaseChanged += OnPhaseChanged;
            battle.ReactionResolved += HandleReactionResolved;
            battle.AutoBattleChanged += SetAutoBattle; SetAutoBattle(battle.IsAutoBattle);
            battle.ReactionTimingSubmitted += HandleTimingSubmitted;
            battle.WeakPointsChanged += RefreshWeakPoints;
            battle.DamageApplied += HandleDamageApplied;
            battle.WeakPointExposed += HandleWeakPointExposed;
            battle.PlayerSkillWindupStarted+=HandleSkillWindupStarted;
            battle.PlayerSkillTimingStarted+=HandleSkillTimingStarted;
            battle.PlayerSkillInputRecorded+=HandleSkillInput;
            battle.PlayerSkillTimingResolved+=HandleSkillResolved;
            battle.NotificationQueue.Started+=HandleNotification;
            battle.ResonanceSkillResolved+=HandleResonanceSkillResolved;
            var cutscenePlayer=GetComponent<TraumaCutscenePlayer>()??gameObject.AddComponent<TraumaCutscenePlayer>();
            cutscenePlayer.Configure(battle,traumaCutscene);
            var erosionOverlay=GetComponent<ErosionStateOverlay>()??gameObject.AddComponent<ErosionStateOverlay>();
            erosionOverlay.Bind(battle);
            if(skillTiming)skillTiming.Bind(battle);
            if (timingBar) timingBar.Configure(battle.TimingConfig);
            RefreshFromExistingBattle();
        }

        CombatNumberView CreateCombatNumberView()
        {
            var go = new GameObject("WorldCombatNumbers", typeof(RectTransform), typeof(CombatNumberView));
            var canvas = GetComponentInParent<Canvas>();
            go.transform.SetParent(canvas ? canvas.transform : transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            rect.SetAsLastSibling();
            return go.GetComponent<CombatNumberView>();
        }
        void OnPhaseChanged(BattlePhase previous, BattlePhase next)
        {
            RefreshFromExistingBattle();
            if(next==BattlePhase.ReactionChoice)FadeReactionChoiceIn();else if(previous==BattlePhase.ReactionChoice)FadeReactionChoiceOut();
            if(next==BattlePhase.ReactionTiming&&timingBar&&battle.SelectedReaction.HasValue)timingBar.Show(battle.SelectedReaction.Value);else if(timingBar)timingBar.Hide();
            if(next==BattlePhase.TurnSelection&&battle.CurrentActor==battle.Boss&&!enemyTurnAnnounced)
            {
                enemyTurnAnnounced=true;
                reactionToast?.Show("Enemy 턴",new Color(1f,.32f,.22f),1.15f);
            }
            if(next==BattlePhase.EnemyAttackAnnouncement)bossAttackStarted=true;
            if(next==BattlePhase.PlayerCommand&&bossAttackStarted)
            {
                reactionToast?.Show("Player 턴",new Color(.25f,.7f,1f),1.15f);
                bossAttackStarted=false;enemyTurnAnnounced=false;
            }
            if(next==BattlePhase.Initializing){bossAttackStarted=false;enemyTurnAnnounced=false;resonanceDialogueShown=false;chaosGauge?.ResetView();}
            if(next!=BattlePhase.Victory&&next!=BattlePhase.Defeat)resultShown=false;
        }
        void FadeReactionChoiceIn()
        {
            if(!reactionChoicePanel)return;
            reactionChoiceGroup=EnsureReactionChoiceGroup();
            if(!reactionChoiceGroup)return;
            reactionChoiceFadingOut=false;reactionChoiceTween?.Kill();reactionChoicePanel.SetActive(true);reactionChoiceGroup.alpha=0;reactionChoiceGroup.interactable=false;reactionChoiceGroup.blocksRaycasts=false;
            reactionChoiceTween=DOTween.To(()=>reactionChoiceGroup.alpha,x=>reactionChoiceGroup.alpha=x,1f,.32f).SetEase(Ease.OutCubic).SetUpdate(true)
                .OnComplete(()=>{if(reactionChoiceGroup){reactionChoiceGroup.interactable=true;reactionChoiceGroup.blocksRaycasts=true;}});
        }
        void FadeReactionChoiceOut()
        {
            if(!reactionChoicePanel)return;
            reactionChoiceGroup=EnsureReactionChoiceGroup();
            if(!reactionChoiceGroup){reactionChoicePanel.SetActive(false);return;}
            reactionChoiceFadingOut=true;reactionChoicePanel.SetActive(true);reactionChoiceTween?.Kill();reactionChoiceGroup.interactable=false;reactionChoiceGroup.blocksRaycasts=false;
            reactionChoiceTween=DOTween.To(()=>reactionChoiceGroup.alpha,x=>reactionChoiceGroup.alpha=x,0f,.18f).SetEase(Ease.InCubic).SetUpdate(true)
                .OnComplete(()=>{reactionChoiceFadingOut=false;if(reactionChoicePanel)reactionChoicePanel.SetActive(false);});
        }
        CanvasGroup EnsureReactionChoiceGroup()
        {
            if(!reactionChoicePanel)return null;
            // The panel reference can be replaced by prefab migration or scene rebinding.
            // Always resolve against the current panel so a stale/destroyed component is never used.
            var group=reactionChoicePanel.GetComponent<CanvasGroup>();
            return group?group:reactionChoicePanel.AddComponent<CanvasGroup>();
        }
        void SubmitTimingInput(){if(battle!=null)battle.SubmitTimingInput();}
        void HandleTimingSubmitted(ReactionType type,float normalized,TimingResult timing){if(timingBar)timingBar.SetSubmitted(type,normalized,timing);}
        void ShowBattleResult(bool victory){HideReactionWindow();if(reactionPointOverlay)reactionPointOverlay.SetPoints(null);if(attackTelegraph)attackTelegraph.gameObject.SetActive(false);if(hudCanvasGroup){hudCanvasGroup.alpha=.5f;hudCanvasGroup.interactable=false;hudCanvasGroup.blocksRaycasts=false;}if(resultOverlay)resultOverlay.Show(victory,battle!=null&&battle.FinalResonanceCompleted);BattleResultRequested?.Invoke();}
        void RestartBattle(){if(battle==null)return;resultShown=false;enemyTurnAnnounced=false;bossAttackStarted=false;Time.timeScale=1f;weaknessNotifications.Clear();weaknessNotification?.Clear();skillTiming?.Hide();chaosGauge?.ResetView();if(resultOverlay)resultOverlay.Hide();if(hudCanvasGroup){hudCanvasGroup.alpha=1;hudCanvasGroup.interactable=true;hudCanvasGroup.blocksRaycasts=true;}if(timingBar)timingBar.Hide();reactionToast?.Clear();combatNumbers?.Clear();if(reactionPointOverlay){reactionPointOverlay.SetSelected(null);reactionPointOverlay.Clear();}battle.RestartBattle();}
        void HandleNotification(CombatPresentationNotification item)
        {
            if(!weaknessNotification)return;
            Color color=item.Type==CombatNotificationType.Break?new Color(1f,.45f,.15f):
                item.Type==CombatNotificationType.WeaknessExposure?new Color(.8f,.42f,1f):new Color(.72f,.2f,1f);
            weaknessNotification.Show(item.Message,color);
        }
        void ShowResonanceDialogue()
        {
            if(resonanceDialogueShown||battle==null||battle.Trauma.Phase!=TraumaPhase.ResonantSeal)return;
            resonanceDialogueShown=true;
            reactionToast?.Show("흑마법사: “이번에는 혼자 막지 않겠다.”",new Color(.5f,.85f,1f),1.8f);
        }
        void HandleResonanceSkillResolved()
        {
            reactionToast?.Show("WEAKNESS BREAK",new Color(1f,.72f,.15f),1.1f);
            reactionToast?.Show("공명하는 흑염",new Color(.72f,.38f,1f),1.1f);
            reactionToast?.Show("카오스 합동기 사용 가능",new Color(1f,.86f,.28f),1.2f);
        }
        void StartChaosCombo(){if(battle!=null)battle.StartTeamSkill();}
        void UnbindSkillTiming(){battle.PlayerSkillWindupStarted-=HandleSkillWindupStarted;battle.PlayerSkillTimingStarted-=HandleSkillTimingStarted;battle.PlayerSkillInputRecorded-=HandleSkillInput;battle.PlayerSkillTimingResolved-=HandleSkillResolved;}
        void HandleSkillWindupStarted(SkillData skill)
        {
            if(battle?.CurrentActor==null)return;
            SetCasterFocus(battle.CurrentActor.UnitId);
            if(skillTiming)skillTiming.Show(battle.CurrentActor.DisplayName,battle.SkillDisplayName(skill),PortraitFor(battle.CurrentActor.UnitId),battle.PendingActiveCommand);
        }
        void HandleSkillTimingStarted(SkillData skill){if(skillTiming)skillTiming.Show(battle.CurrentActor.DisplayName,skill.DisplayName,null,battle.PendingActiveCommand);}
        void HandleSkillInput(SkillActiveCommandResult result){if(skillTiming&&battle.PendingSkill!=null)skillTiming.RecordInput((battle.PendingActiveCommand.ImpactTime+result.InputOffset)/battle.PendingActiveCommand.TimingDuration);}
        void HandleSkillResolved(SkillActiveCommandResult result){if(skillTiming)skillTiming.ShowResult(result);}
        void HandleDamageApplied(DamageResult result){combatNumbers?.Show(result);if(result.targetId=="boss")bossStatus?.SetBossHP(result.remainingHP,result.maxHP,true);else UpdateCharacterHP(result.targetId,result.remainingHP,result.maxHP);}
        void HandleWeakPointExposed(ActiveWeakPointExposure point)
        {
            if(point==null)return;
            RefreshWeakPoints();
        }
        void FlushWeaknessNotification()
        {
            if(!weaknessNotification||weaknessNotifications.Count==0||reactionToast&&reactionToast.IsShowing)return;
            if(battle.Phase==BattlePhase.ReactionTiming||battle.Phase==BattlePhase.ReactionResult||battle.Phase==BattlePhase.PlayerSkillTiming)return;
            var point=weaknessNotifications.Dequeue();weaknessNotification.Show($"{point.displayName}  {point.remainingTurns}턴 ×{point.stackCount}",new Color(.8f,.42f,1f));
        }
        void HandleReactionResolved(ReactionOutcome outcome)
        {
            bool success = outcome.Timing == TimingResult.Success || outcome.Timing == TimingResult.Perfect;
            if (!success) { OnReactionFailed?.Invoke(); reactionToast?.Show("반응 실패", new Color(1f, .25f, .2f)); return; }
            bool collapseSuccess=battle!=null&&battle.IsCollapseReenactmentActive&&!string.IsNullOrEmpty(battle.CollapseResponseMessage);
            OnReactionSuccess?.Invoke(outcome); string message; Color color;
            if (outcome.ResolvedReaction == ReactionType.Guard) { message = "가드 성공"; color = new Color(.25f, .55f, 1f); OnGuardSuccess?.Invoke(); }
            else if (outcome.ResolvedReaction == ReactionType.Dodge) { message = outcome.Timing == TimingResult.Perfect ? "완벽 회피" : "회피 성공"; color = new Color(.25f, 1f, .45f); OnEvadeSuccess?.Invoke(); }
            else { message = outcome.Timing == TimingResult.Perfect ? "퍼펙트 패링" : "패링 성공"; color = outcome.Timing == TimingResult.Perfect ? new Color(.9f, .6f, 1f) : new Color(1f, .68f, .15f); OnParrySuccess?.Invoke(); if (outcome.Timing == TimingResult.Perfect) OnPerfectParry?.Invoke(); }
            reactionToast?.Show(collapseSuccess?battle.CollapseResponseMessage:message,collapseSuccess?new Color(1f,.76f,.2f):color,collapseSuccess?1.2f:.85f);
            ShowResonanceDialogue();
        }
        void ExposeReactionPoint(ReactionType type)
        {
            if (!reactionPointOverlay) return; var bossObject = GameObject.Find("BossMonster_Golem"); Transform anchor = bossObject ? bossObject.transform : null;
            var pointType = type == ReactionType.Guard ? ReactionPointType.Arm : type == ReactionType.Dodge ? ReactionPointType.Side : ReactionPointType.Core;
            string id = pointType.ToString().ToLowerInvariant(), name = pointType == ReactionPointType.Arm ? "팔 노출" : pointType == ReactionPointType.Side ? "측면 노출" : "코어 노출";
            reactionPointOverlay.SetPoints(new[] { new ReactionPointUIData { ReactionPointId = id, DisplayName = name, AnchorTransform = anchor, PointType = pointType, IsExposed = true, RemainingTurns = 2, DamageMultiplier = type == ReactionType.Parry ? 1.5f : 1.25f, BreakMultiplier = type == ReactionType.Parry ? 1.3f : 1.15f, IsTargetable = true } });
        }
        void HandleWeakPointClicked(string instanceId)
        {
            ReactionPointClicked?.Invoke(instanceId);
            if(battle!=null&&battle.SelectWeakPoint(instanceId))reactionPointOverlay?.SetSelected(instanceId);
        }
        void RefreshWeakPoints()
        {
            if(!reactionPointOverlay||battle==null)return;
            var presentation=battle.GetComponent<PartyBattlePresentation>();var bossObject=GameObject.Find("BossMonster_Golem");Transform anchor=bossObject?bossObject.transform:null;
            reactionPointOverlay.SetPoints(battle.ActiveWeakPoints.Select(x=>new ReactionPointUIData{
                ReactionPointId=x.instanceId,DisplayName=x.displayName,AnchorTransform=x.worldAnchor?x.worldAnchor:presentation?presentation.GetWeakPointAnchor(x.weakPointType):anchor,
                PointType=x.weakPointType==WeakPointType.Arm?ReactionPointType.Arm:x.weakPointType==WeakPointType.Side?ReactionPointType.Side:ReactionPointType.Core,
                IsExposed=true,RemainingTurns=x.remainingTurns,DamageMultiplier=x.damageMultiplier,BreakMultiplier=x.breakMultiplier,
                IsTargetable=x.isTargetable,IsSelected=x.isSelected,CreatedOrder=x.createdOrder,StackCount=x.stackCount}).ToList());
        }
        void HandleReaction(ReactionType type)
        {
            ReactionSelected?.Invoke(type);
            if (battle != null && battle.Phase == BattlePhase.ReactionChoice && battle.ChooseReaction(type)) reactionChoice?.LockSelection(type);
        }

        public void SetBattleUIState(BattleUIState value)
        {
            state = value;
            bool reaction = value == BattleUIState.ReactionWindow;
            Set(partyPanel, true);
            Set(controlPanel, true);
            Set(guideBar, true);
            if(reaction && battle != null && battle.Phase == BattlePhase.ReactionChoice)Set(reactionChoicePanel,true);else if(!reactionChoiceFadingOut)Set(reactionChoicePanel,false);
            Set(reactionTimerPanel, reaction && battle != null && battle.Phase == BattlePhase.ReactionTiming);
            Set(resultPanel, false);
            bool input = value == BattleUIState.PlayerTurn;
            foreach (var pair in cards) pair.Value.SetInputEnabled(input);
            var group = hudCanvasGroup ? hudCanvasGroup : GetComponent<CanvasGroup>();
            if (group) group.interactable = value != BattleUIState.BattlePaused && value != BattleUIState.BattleResult;
        }
        public void SetCurrentTurnActor(string actorId) { foreach (var pair in cards) pair.Value.SetSelected(pair.Key == actorId); }
        void SetCasterFocus(string actorId){foreach(var pair in cards)pair.Value.SetCasterFocus(pair.Key==actorId,!string.IsNullOrEmpty(actorId));}
        public void SetPartyCharacters(IReadOnlyList<CharacterBattleUIData> characters)
        {
            cards.Clear();
            if (!partyContainer || characters == null) return;
            var fixedCards=partyContainer.GetComponentsInChildren<BattleCharacterCardView>(true)
                .Where(x=>x&&x.gameObject!=characterCardPrefab?.gameObject&&x.gameObject.activeSelf).ToArray();
            if(fixedCards.Length<characters.Count)
            {
                Debug.LogError($"[BattleHUD] 에디터에 고정 배치된 캐릭터 카드가 부족합니다. 필요={characters.Count}, 배치={fixedCards.Length}",this);
                return;
            }
            for (int i = 0; i < characters.Count; i++)
            {
                var card=fixedCards[i];card.gameObject.SetActive(true);card.SetData(characters[i]);
                card.Clicked += id => CharacterCardClicked?.Invoke(id);
                card.SkillClicked += (id, index) => { ActiveSkillClicked?.Invoke(id, index); SelectExistingSkill(id, index); };
                card.PassiveTooltipRequested += id => PassiveTooltipRequested?.Invoke(id);
                cards[characters[i].CharacterId] = card;
            }
        }
        public void UpdateCharacterHP(string id, float current, float max) { if (cards.TryGetValue(id, out var card)) card.SetHP(current, max); }
        public void SetCharacterSelected(string id, bool selected) { if (cards.TryGetValue(id, out var card)) card.SetSelected(selected); }
        public void SetActiveSkill(string id, int index, SkillBattleUIData data) { if (cards.TryGetValue(id, out var card)) card.SetSkill(index, data); }
        public void SetSkillCooldown(string id, int index, int remaining, int max) { if (cards.TryGetValue(id, out var card)) card.SetCooldown(index, remaining, max); }
        public void SetPassiveSkill(string id, PassiveBattleUIData data) { if (cards.TryGetValue(id, out var card)) card.SetPassive(data); }
        public void ShowReactionWindow(ReactionPromptUIData data) { SetBattleUIState(BattleUIState.ReactionWindow); Set(reactionChoicePanel,true);Set(reactionTimerPanel,false);if (reactionChoice) reactionChoice.Show(data); if (attackTelegraph) attackTelegraph.SetData(data); }
        public void SetReactionTimer(float normalized, float seconds) { if (reactionTimer) reactionTimer.SetTimer(normalized, seconds); }
        public void SetSelectedReaction(ReactionType type) { if (reactionChoice) reactionChoice.SetSelected(type); }
        public void HideReactionWindow() { Set(reactionChoicePanel, false); Set(reactionTimerPanel, false); }
        public void SetSupportData(SupportBattleUIData data) { if (supportSlot) supportSlot.SetData(data); }
        public void SetSupportAvailable(bool value) { if (supportSlot) supportSlot.SetAvailable(value); }
        public void SetAutoBattle(bool value) { if (autoToggle) autoToggle.SetValue(value); }
        public void SetChaosGauge(float value) { if (chaosGauge) chaosGauge.SetValue(value); }
        public void SetGuideMessage(string message) { if (battleGuide) battleGuide.SetMessage(message); }

        void RefreshFromExistingBattle()
        {
            if (battle == null || battle.Party == null) return;
            SetBattleUIState(MapState(battle.Phase));
            SetCurrentTurnActor(battle.CurrentActor?.UnitId);
            var party = battle.Party.Units.Where(x => x.Team == BattleTeam.Player).Select(ToCharacterData).ToList();
            bool rebuild = cards.Count != party.Count || party.Any(x => !cards.ContainsKey(x.CharacterId));
            if (rebuild) SetPartyCharacters(party); else for (int i = 0; i < party.Count; i++) { cards[party[i].CharacterId].SetData(party[i]); cards[party[i].CharacterId].SetSelected(party[i].CharacterId == battle.CurrentActor?.UnitId); }
            foreach(var unit in battle.Party.Units.Where(x=>x.Team==BattleTeam.Player))if(cards.TryGetValue(unit.UnitId,out var card))card.SetActionState(!unit.IsAlive,battle.HasActed(unit.UnitId),battle.CanCharacterAct(unit.UnitId));
            if (battle.Chaos != null) SetChaosGauge(battle.Chaos.Max <= 0 ? 0 : (float)battle.Chaos.Current / battle.Chaos.Max);
            if(timingBar)timingBar.SetWindowScale(battle.Trauma.TimingWindowScale);
            if(skillTiming&&battle.Phase==BattlePhase.PlayerSkillTiming)skillTiming.SetProgress(battle.SkillCursorNormalized);
            else if(skillTiming&&battle.Phase!=BattlePhase.PlayerActionWindup&&battle.Phase!=BattlePhase.PlayerActionImpact)skillTiming.Hide();
            bool casterPhase=battle.Phase==BattlePhase.PlayerActionWindup||battle.Phase==BattlePhase.PlayerSkillTiming||battle.Phase==BattlePhase.PlayerActionImpact;
            if(casterPhase&&battle.CurrentActor!=null)SetCasterFocus(battle.CurrentActor.UnitId);
            else SetCasterFocus(null);
            if(chaosGauge)chaosGauge.SetState(battle.IsChaosComboExecuting?ChaosGaugeView.ChaosGaugeState.Executing:
                battle.Phase==BattlePhase.Victory||battle.Phase==BattlePhase.Defeat?ChaosGaugeView.ChaosGaugeState.Disabled:
                battle.Trauma.TeamSkillLocked&&battle.Chaos.IsFull?ChaosGaugeView.ChaosGaugeState.Locked:
                battle.TeamSkillAvailable?ChaosGaugeView.ChaosGaugeState.Ready:
                battle.Chaos.Current<=0?ChaosGaugeView.ChaosGaugeState.Empty:ChaosGaugeView.ChaosGaugeState.Charging);
            if(chaosGauge&&battle.TeamSkillAvailable)chaosGauge.SetSkillName(battle.TeamSkillDisplayName);
            if (bossStatus && battle.Boss != null) bossStatus.SetBossData(new BossBattleUIData { BossId=battle.Boss.UnitId, DisplayName=battle.Boss.DisplayName, Portrait=bossPortrait, CurrentHP=battle.Boss.CurrentHp, MaxHP=battle.Boss.MaxHp, CurrentPhase=1, IsDefeated=!battle.Boss.IsAlive });
            if(breakGauge&&battle.BossBreak!=null)breakGauge.SetValue(battle.BossBreak.CurrentBreak,battle.BossBreak.MaxBreak);
            bool choicePhase=battle.Phase==BattlePhase.ReactionChoice;bool timingPhase=battle.Phase==BattlePhase.ReactionTiming;
            if(choicePhase)Set(reactionChoicePanel,true);else if(!reactionChoiceFadingOut)Set(reactionChoicePanel,false);Set(reactionTimerPanel,timingPhase);
            if(attackTelegraph)Set(attackTelegraph.gameObject,battle.Phase==BattlePhase.EnemyAttackAnnouncement||choicePhase);
            if (timingBar && battle.Phase == BattlePhase.ReactionTiming) timingBar.SetProgress(battle.TimingNormalizedPosition,battle.TimingDuration*(1f-battle.TimingNormalizedPosition));
            if (battle.Phase == BattlePhase.ReactionChoice)
            {
                var prompt = new ReactionPromptUIData { DurationSeconds = battle.ActivePattern?.ReactionConfirmDuration ?? 0 };
                prompt.AttackName = battle.ActivePattern?.DisplayName ?? "보스 공격"; prompt.TargetType = "단일 대상"; prompt.HitCount = battle.ActivePattern?.HitCount ?? 1; if (battle.ReactionTarget != null) prompt.TargetCharacterIds.Add(battle.ReactionTarget.DisplayName);
                prompt.Options.Add(new ReactionOptionUIData { Type = ReactionType.Guard, DisplayName = "가드", Description = "피해 감소 · 안정적" });
                prompt.Options.Add(new ReactionOptionUIData { Type = ReactionType.Dodge, DisplayName = "회피", Description = "피해 무효 · 순서 이득" });
                prompt.Options.Add(new ReactionOptionUIData { Type = ReactionType.Parry, DisplayName = "패리", Description = "고위험 반격 · 카오스 증가" });
                prompt.AttackName=battle.ActivePattern?.DisplayName??"보스 공격";prompt.TargetType=battle.ActivePattern!=null&&battle.ActivePattern.HitCount>1?"연속 공격":"단일 공격";
                if(battle.IsCollapseReenactmentActive)prompt.SequenceText=battle.CollapseReenactmentSequence;
                prompt.GuardAvailable=battle.ActivePattern!=null&&(battle.ActivePattern.AllowedReactions&PlayerReactionOptions.Guard)!=0;
                prompt.EvadeAvailable=battle.ActivePattern!=null&&(battle.ActivePattern.AllowedReactions&PlayerReactionOptions.Dodge)!=0;
                prompt.ParryAvailable=battle.ActivePattern!=null&&(battle.ActivePattern.AllowedReactions&PlayerReactionOptions.Parry)!=0;
                prompt.Options.Clear();
                prompt.Options.Add(new ReactionOptionUIData{Type=ReactionType.Guard,DisplayName="가드",Description="안정적으로 피해를 감소시킵니다.",IsAvailable=prompt.GuardAvailable});
                prompt.Options.Add(new ReactionOptionUIData{Type=ReactionType.Dodge,DisplayName="회피",Description="정확한 타이밍에 피해를 무효화합니다.",IsAvailable=prompt.EvadeAvailable});
                prompt.Options.Add(new ReactionOptionUIData{Type=ReactionType.Parry,DisplayName="패링",Description="위험하지만 반격과 높은 보상을 얻습니다.",IsAvailable=prompt.ParryAvailable});
                if(battle.IsCollapseReenactmentActive)
                {
                    var recommended=CollapseReenactmentRules.RecommendedReaction(battle.CollapseReenactmentStep);prompt.RecommendedReaction=recommended;
                    var option=prompt.Options[(int)recommended];option.DisplayName=$"권장 · {option.DisplayName}";
                    option.Description=recommended==ReactionType.Guard?"파티 피해 감소 · 팔 약점 노출":recommended==ReactionType.Dodge?"완전 회피 · 안전 경로 확보":"공격 반사 · 브레이크 대폭 증가";
                }
                if (reactionChoice) reactionChoice.Show(prompt);
                if (attackTelegraph) attackTelegraph.SetData(prompt);
            }
            if (battle.Phase == BattlePhase.EnemyAttackWindup || battle.Phase == BattlePhase.ReactionTiming) SetReactionTimer(1f - battle.GaugeNormalizedPosition, Mathf.Max(0, battle.ImpactRemaining));
            if (battle.LastReaction.HasValue && resultText) resultText.text = ReactionResultFormatter.Format(battle.SelectedReaction ?? battle.LastReaction.Value.ResolvedReaction, battle.CurrentTimingGrade).Title;
            SetGuideMessage(RoundGuideFor(battle.Phase));
        }
        CharacterBattleUIData ToCharacterData(BattleUnitRuntime unit)
        {
            var data = new CharacterBattleUIData { CharacterId = unit.UnitId, DisplayName = unit.DisplayName, ClassName = unit.DisplayName, Level = 60, CurrentHP = unit.CurrentHp, MaxHP = unit.MaxHp, Portrait = PortraitFor(unit.UnitId), PassiveSkill = new PassiveBattleUIData { DisplayName = "생존자의 의지", Description = "전투 중 항상 적용", Icon = activeSkillIcons != null && activeSkillIcons.Length > 3 ? activeSkillIcons[3] : null } };
            for (int i = 0; i < unit.Skills.Count && i < 2; i++) { var s = unit.Skills[i];bool resonance=battle.IsTransformedResonanceSkill(unit,s);bool erosion=battle.Trauma.ErosionActive&&(unit.UnitId=="dark_wizard"||unit.UnitId=="kundun")&&(s.CooldownTurns>0||s.Amount>=300); data.ActiveSkills.Add(new SkillBattleUIData { DisplayName = battle.SkillDisplayName(unit,s), Description = resonance?$"높은 피해 · 체력 소모 없음 · 약점 정밀 공격 · 브레이크":erosion?$"높은 피해 · 자신의 체력 소모 · 불안정한 광역 공격 · 침식 축적":s.Effect == SkillEffectType.Heal ? $"회복 {s.Amount}" : $"피해 {s.Amount} · 브레이크 {s.BreakDamage}", Icon = activeSkillIcons != null && i < activeSkillIcons.Length ? activeSkillIcons[i] : null, RemainingTurns = unit.GetCooldown(s.Id), MaxTurns = s.CooldownTurns, IsAvailable = unit.CanUse(s),IsHighlighted=battle.IsResonanceSkillHighlighted(unit,s) }); }
            if(!battle.CanCharacterAct(unit.UnitId))foreach(var skill in data.ActiveSkills)skill.IsAvailable=false;
            return data;
        }
        Sprite PortraitFor(string id) { if (id == "black_knight") return blackKnightPortrait; if (id == "dark_wizard") return darkWizardPortrait; if (id == "fairy") return fairyPortrait; return bossPortrait; }
        void SelectExistingSkill(string id, int index)
        {
            var actor=battle?.Party?.Find(id);if(actor==null||index<0||index>=actor.Skills.Count)return;
            battle.SelectSkill(id,actor.Skills[index].Id);
        }
        static BattleUIState MapState(BattlePhase phase)
        {
            if (phase == BattlePhase.PlayerCommand) return BattleUIState.PlayerTurn;
            if (phase == BattlePhase.ReactionChoice || phase == BattlePhase.EnemyAttackWindup || phase == BattlePhase.ReactionTiming) return BattleUIState.ReactionWindow;
            if (phase == BattlePhase.ReactionResult) return BattleUIState.ReactionResolved;
            if (phase == BattlePhase.Victory || phase == BattlePhase.Defeat) return BattleUIState.BattleResult;
            return phase == BattlePhase.Initializing ? BattleUIState.Intro : BattleUIState.EnemyTurn;
        }
        static string GuideFor(BattlePhase phase)
        {
            if (phase == BattlePhase.ReactionChoice) return "보스의 공격에 대응할 반응을 선택하세요.";
            if (phase == BattlePhase.ReactionTiming) return "강조된 구간에 맞춰 입력하세요.";
            if (phase == BattlePhase.PlayerCommand) return "스킬을 선택하세요.";
            return "플레이어 턴과 적 턴이 번갈아 진행됩니다.";
        }
        static string RoundGuideFor(BattlePhase phase)
        {
            if(phase==BattlePhase.ReactionChoice)return "대응 선택: 가드·회피·패링 중 하나를 선택하세요.";
            if(phase==BattlePhase.ReactionTiming)return "대응 타이밍: 강조된 구간에 맞춰 입력하세요.";
            if(phase==BattlePhase.PlayerCommand)return "플레이어 턴: 행동할 캐릭터와 스킬을 선택하세요.";
            return "적 턴: 보스의 공격 의도를 확인하세요.";
        }
        static void Set(GameObject target, bool value) { if (target && target.activeSelf != value) target.SetActive(value); }
    }

    public sealed class TraumaCutscenePlayer : MonoBehaviour
    {
        const string BlackKnightLine="또다시 모두를 잃을 수는 없어. 이번에도 내가 막아야 해";
        PartyBattleController battle; VideoClip clip; VideoPlayer player; GameObject overlay,videoScreen,dialogueBubble; RenderTexture texture; CanvasGroup videoGroup; bool finishing; Coroutine sequence;
        public bool IsPlaying => overlay && overlay.activeSelf;
        public void Configure(PartyBattleController controller,VideoClip videoClip)
        {
            if(battle==controller&&clip==videoClip)return;
            Unbind();battle=controller;clip=videoClip;
            if(battle){battle.TraumaCutsceneRequested+=Play;battle.PhaseChanged+=OnCutscenePhaseChanged;}
        }
        void Play()
        {
            if(!battle)return;
            battle.GetComponent<PartyBattlePresentation>()?.PlayTraumaCutsceneReaction();
            EnsureOverlay();finishing=false;overlay.SetActive(true);videoScreen.SetActive(false);dialogueBubble.SetActive(true);
            if(sequence!=null)StopCoroutine(sequence);sequence=StartCoroutine(DialogueThenCutscene());
        }
        IEnumerator DialogueThenCutscene()
        {
            float until=Time.unscaledTime+2f;
            while(Time.unscaledTime<until){PositionDialogue();yield return null;}
            dialogueBubble.SetActive(false);
            if(!clip){Debug.LogWarning("[TraumaCutscene] VideoClip is not assigned; resuming battle.");FinishCutscene();yield break;}
            videoGroup.alpha=0f;videoScreen.SetActive(true);player.clip=clip;player.Prepare();sequence=null;
        }
        void PositionDialogue()
        {
            var bubbleRect=(RectTransform)dialogueBubble.transform;Vector2 screenPoint=new Vector2(Screen.width*.5f,Screen.height*.68f);
            var presentation=battle?battle.GetComponent<PartyBattlePresentation>():null;
            if(presentation&&presentation.TryGetDamageNumberPosition("dark_wizard",out var world))
            {
                var camera=Camera.main;if(camera)screenPoint=(Vector2)camera.WorldToScreenPoint(world)+Vector2.up*70f;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)overlay.transform,screenPoint,null,out var local);
            bubbleRect.anchoredPosition=local;
        }
        void EnsureOverlay()
        {
            if(overlay)return;
            // Keep the cutscene canvas outside the HUD hierarchy so parent layout,
            // scale and masks can never shrink it to the size of a HUD icon.
            overlay=new GameObject("TraumaCutsceneOverlay",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            overlay.transform.SetParent(null,false);
            var overlayRect=(RectTransform)overlay.transform;overlayRect.anchorMin=Vector2.zero;overlayRect.anchorMax=Vector2.one;
            overlayRect.pivot=new Vector2(.5f,.5f);overlayRect.anchoredPosition=Vector2.zero;overlayRect.offsetMin=overlayRect.offsetMax=Vector2.zero;
            var canvas=overlay.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.overrideSorting=true;canvas.sortingOrder=1000;
            var scaler=overlay.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
            videoScreen=new GameObject("Video",typeof(RectTransform),typeof(RawImage),typeof(CanvasGroup));videoScreen.transform.SetParent(overlay.transform,false);
            var rect=(RectTransform)videoScreen.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            texture=new RenderTexture(Mathf.Max(1280,Screen.width),Mathf.Max(720,Screen.height),0,RenderTextureFormat.ARGB32){name="TraumaCutsceneRT"};texture.Create();videoScreen.GetComponent<RawImage>().texture=texture;
            videoGroup=videoScreen.GetComponent<CanvasGroup>();videoGroup.alpha=0f;videoGroup.interactable=false;videoGroup.blocksRaycasts=true;
            player=videoScreen.AddComponent<VideoPlayer>();player.playOnAwake=false;player.waitForFirstFrame=true;player.isLooping=false;player.renderMode=VideoRenderMode.RenderTexture;player.targetTexture=texture;player.audioOutputMode=VideoAudioOutputMode.Direct;
            player.prepareCompleted+=Prepared;player.loopPointReached+=Completed;player.errorReceived+=Failed;overlay.SetActive(false);
            dialogueBubble=new GameObject("BlackKnightDialogue",typeof(RectTransform),typeof(Image));dialogueBubble.transform.SetParent(overlay.transform,false);
            var bubbleRect=(RectTransform)dialogueBubble.transform;bubbleRect.anchorMin=bubbleRect.anchorMax=new Vector2(.5f,.5f);bubbleRect.sizeDelta=new Vector2(760,110);
            var bubbleImage=dialogueBubble.GetComponent<Image>();bubbleImage.color=new Color(.035f,.025f,.02f,.94f);bubbleImage.raycastTarget=false;
            var textObject=new GameObject("Line",typeof(RectTransform),typeof(TextMeshProUGUI));textObject.transform.SetParent(dialogueBubble.transform,false);
            var textRect=(RectTransform)textObject.transform;textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;textRect.offsetMin=new Vector2(28,14);textRect.offsetMax=new Vector2(-28,-14);
            var line=textObject.GetComponent<TextMeshProUGUI>();line.text=BlackKnightLine;line.fontSize=28;line.alignment=TextAlignmentOptions.Center;line.color=Color.white;line.raycastTarget=false;
        }
        void LateUpdate()
        {
            if(!overlay||!overlay.activeSelf)return;
            var rect=(RectTransform)overlay.transform;rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,Screen.width);rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,Screen.height);
            rect.anchoredPosition=Vector2.zero;
        }
        void Prepared(VideoPlayer source)
        {
            if(finishing)return;source.Play();if(sequence!=null)StopCoroutine(sequence);sequence=StartCoroutine(FadeVideo(0f,1f,.5f,null));
        }
        void Completed(VideoPlayer source)
        {
            if(finishing)return;if(sequence!=null)StopCoroutine(sequence);sequence=StartCoroutine(FadeVideo(videoGroup?videoGroup.alpha:1f,0f,.6f,FinishAfterFade));
        }
        void Failed(VideoPlayer source,string message)
        {
            Debug.LogError($"[TraumaCutscene] {message}");if(sequence!=null)StopCoroutine(sequence);sequence=StartCoroutine(FadeVideo(videoGroup?videoGroup.alpha:1f,0f,.25f,FinishAfterFade));
        }
        IEnumerator FadeVideo(float from,float to,float duration,Action completed)
        {
            float elapsed=0f;if(videoGroup)videoGroup.alpha=from;
            while(elapsed<duration){elapsed+=Time.unscaledDeltaTime;if(videoGroup)videoGroup.alpha=Mathf.Lerp(from,to,Mathf.Clamp01(elapsed/duration));yield return null;}
            if(videoGroup)videoGroup.alpha=to;sequence=null;completed?.Invoke();
        }
        void FinishAfterFade()=>FinishCutscene();
        void OnCutscenePhaseChanged(BattlePhase previous,BattlePhase next){if(next==BattlePhase.Initializing)FinishCutscene();}
        void FinishCutscene(){if(finishing)return;finishing=true;if(sequence!=null){StopCoroutine(sequence);sequence=null;}if(player){player.Stop();player.clip=null;}if(videoGroup)videoGroup.alpha=0f;if(dialogueBubble)dialogueBubble.SetActive(false);if(overlay)overlay.SetActive(false);battle?.CompleteTraumaCutscene();}
        void Unbind(){if(battle){battle.TraumaCutsceneRequested-=Play;battle.PhaseChanged-=OnCutscenePhaseChanged;}battle=null;}
        void OnDestroy(){Unbind();if(player){player.prepareCompleted-=Prepared;player.loopPointReached-=Completed;player.errorReceived-=Failed;}if(texture){texture.Release();Destroy(texture);}if(overlay)Destroy(overlay);}
    }
}
