using System;
using System.Collections.Generic;
using System.Linq;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Input;
using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    [RequireComponent(typeof(ReactionInputController))]
    public sealed class PartyBattleController : MonoBehaviour
    {
        [SerializeField] EnemyPatternDefinition enemyPattern;
        [SerializeField] EnemyPatternDefinition[] enemyPatterns;
        [SerializeField] CharacterDefinition[] partyDefinitions;
        [SerializeField] CharacterDefinition bossDefinition;
        [SerializeField] ChaosRewardDefinition chaosRewards;
        [SerializeField] TeamSkillDefinition teamSkillDefinition;
        [SerializeField] SkillDefinition[] activeCommandDefinitions;
        [SerializeField] ReactionPresentationDefinition reactionPresentation;
        [SerializeField] float playerWindup=.25f, playerRecovery=.35f;
        [SerializeField] float playerImpactResultHold=.3f;
        [SerializeField] float teamWindup=.6f, teamRecovery=.6f;
        [SerializeField] int targetRandomSeed=731;
        [SerializeField] bool enableDebugCommands=true;
        [SerializeField] float gaugeSpeedMultiplier=1f;
        [SerializeField] ReactionTimingConfig reactionTimingConfig;
        [SerializeField, HideInInspector] bool autoBattle;
        [Header("Combat Pacing")]
        [SerializeField] CombatPacingMode pacingMode = CombatPacingMode.Presentation;
        [SerializeField] CombatPacingProfile fastPacingProfile;
        [SerializeField] CombatPacingProfile normalPacingProfile;
        [SerializeField] CombatPacingProfile presentationPacingProfile;
        [SerializeField, Min(1)] int maxActiveWeakPoints=5;
        [SerializeField] WeakPointOverflowPolicy weakPointOverflowPolicy=WeakPointOverflowPolicy.ExpireOldest;
        [SerializeField, Range(1,9)] int maxWeakPointStack=3;
        [SerializeField, Min(1)] int weakPointLifetimeTurns=2;

        ReactionInputController input;
        BattleTargetSelector targetSelector;
        ChaosRewardTable rewards;
        TeamSkillData teamSkill;
        TeamSkillExecutor teamExecutor;
        BreakGauge bossBreak;
        EnemyAttackPattern activePattern;
        SkillData pendingSkill;
        SkillActiveCommandData pendingActiveCommand;
        BattleUnitRuntime pendingTarget;
        ReactionType? selectedReaction;
        float? reactionInputTime;
        float? reactionInputNormalized;
        float phaseElapsed, enemyTimelineElapsed;
        double reactionTimingStart,skillTimelineStart,reactionInputTimestamp,skillInputTimestamp;
        float? skillInputOffset;
        SkillActiveCommandResult lastSkillTiming;
        int skillTimingSessionId;
        bool skillSuccessCue,skillPerfectCue;
        int inputUnlockFrame;
        double inputUnlockTime;
        bool impactApplied, chaosGranted, actionScheduled, bossCancelPending, resumeBossAfterStagger;
        bool approachCueSent,successCueSent,perfectCueSent,releaseCueSent,impactCueSent;
        bool traumaCutscenePaused;
        bool traumaCutscenePlayed;
        int inputSessionId;
        readonly Queue<float> recentOffsets=new Queue<float>();
        readonly List<ActiveWeakPointExposure> activeWeakPoints=new List<ActiveWeakPointExposure>();
        int weakPointSerial;
        CombatPacingProfile runtimePacingProfile;
        readonly CombatPresentationQueue notificationQueue=new CombatPresentationQueue();
        int battleSessionId;
        bool firstTurn;
        int patternIndex;
        TraumaCombatState trauma;
        string lastCombatRuleMessage;
        string collapseResponseMessage;
        readonly HashSet<string> actedThisRound=new HashSet<string>();
        int roundNumber;
        int collapseReenactmentStep=-1;
        int erosionBossTurnsElapsed;
        bool collapseReenactmentUsed;
        bool erosionDamageAmplified;
        int collapseSuccessfulResponses;
        bool resonanceSkillAwaitingUse;
        bool finalResonanceCompleted;

        public event Action<BattlePhase,BattlePhase> PhaseChanged;
        public event Action<BattleUnitRuntime> CurrentActorChanged;
        public event Action<ReactionOutcome> ReactionResolved;
        public event Action TurnOrderChanged;
        public event Action TeamSkillStarted,TeamSkillImpact,TeamSkillCompleted;
        public event Action<ReactionPresentationCue> PresentationCue;
        public event Action<bool> AutoBattleChanged;
        public event Action<ReactionType,float,TimingResult> ReactionTimingSubmitted;
        public event Action WeakPointsChanged;
        public event Action<string,int> SkillUsed;
        public event Action<ActiveWeakPointExposure> WeakPointExposed;
        public event Action<DamageResult> DamageApplied;
        public event Action<SkillData> PlayerSkillWindupStarted,PlayerSkillTimingStarted;
        public event Action PlayerSkillSuccessWindowEntered,PlayerSkillPerfectWindowEntered,PlayerSkillImpact,PlayerSkillRecoveryStarted;
        public event Action<SkillActiveCommandResult> PlayerSkillInputRecorded,PlayerSkillTimingResolved;
        public event Action TraumaChanged;
        public event Action TraumaCutsceneRequested,TraumaCutsceneCompleted;
        public event Action<int> CollapseResponseSucceeded;
        public event Action ResonanceSkillResolved;

        public BattlePhase Phase { get; private set; }
        public BattlePartyRuntime Party { get; private set; }
        public BattleUnitRuntime Boss { get; private set; }
        public BattleUnitRuntime CurrentActor { get; private set; }
        public BattleUnitRuntime ReactionTarget { get; private set; }
        public PartyChaosGaugeRuntime Chaos { get; private set; }
        public BreakGauge BossBreak => bossBreak;
        public ReactionOutcome? LastReaction { get; private set; }
        public int LastChaosEarned { get; private set; }
        public float EnemyTimelineElapsed=>enemyTimelineElapsed;
        public float GaugeNormalizedPosition=>activePattern==null?0:ReactionGaugeMapping.Map(activePattern,selectedReaction??ReactionType.Guard,enemyTimelineElapsed,reactionInputTime).Cursor;
        public float GaugeCursorNormalizedPosition=>reactionInputTime.HasValue?
            ReactionGaugeMapping.Map(activePattern,selectedReaction??ReactionType.Guard,enemyTimelineElapsed,reactionInputTime).Input:GaugeNormalizedPosition;
        public float? InputNormalizedPosition=>reactionInputTime.HasValue?(float?)ReactionGaugeMapping.Map(activePattern,selectedReaction??ReactionType.Guard,enemyTimelineElapsed,reactionInputTime).Input:null;
        public float ReactionChoiceNormalizedPosition => Phase == BattlePhase.ReactionTiming ? TimingNormalizedPosition : reactionInputNormalized ?? 0f;
        public float TimingNormalizedPosition { get { float raw=Mathf.Clamp01(enemyTimelineElapsed/TimingDuration);return reactionTimingConfig?Mathf.Clamp01(reactionTimingConfig.CursorMovementCurve.Evaluate(raw)):raw; } }
        public float TimingDuration => reactionTimingConfig ? reactionTimingConfig.Duration : 1.8f;
        public ReactionTimingConfig TimingConfig => reactionTimingConfig;
        public float ImpactNormalizedPosition=>activePattern==null?0:activePattern.ImpactTime/Mathf.Max(.001f,activePattern.WindupDuration);
        public float ImpactRemaining=>activePattern==null?0:activePattern.ImpactTime-enemyTimelineElapsed;
        public float? InputOffset=>reactionInputTime.HasValue&&activePattern!=null?reactionInputTime.Value-activePattern.ImpactTime:(float?)null;
        public ReactionType? SelectedReaction=>selectedReaction;
        public EnemyAttackPattern ActivePattern=>activePattern;
        public bool IsReactionInputActive=>Phase==BattlePhase.ReactionTiming&&IsReactionGaugeReady&&!reactionInputTime.HasValue&&Time.frameCount>inputUnlockFrame&&Time.unscaledTimeAsDouble>=inputUnlockTime;
        public TimingGrade CurrentTimingGrade=>activePattern==null||!selectedReaction.HasValue?TimingGrade.NotAllowed:
            ReactionTimingGradeJudge.Judge(activePattern,selectedReaction.Value,reactionInputTime);
        public ReactionGaugeLayout GaugeLayout=>activePattern==null?default:
            ReactionGaugeMapping.Map(activePattern,selectedReaction??ReactionType.Guard,enemyTimelineElapsed,reactionInputTime);
        public ReactionAssistLevel AssistLevel=>reactionPresentation?reactionPresentation.AssistLevel:ReactionAssistLevel.Full;
        public ReactionPresentationDefinition PresentationSettings=>reactionPresentation;
        public IReadOnlyCollection<float> RecentOffsets=>recentOffsets;
        public int InputSessionId=>inputSessionId;
        public IReadOnlyList<BattleUnitRuntime> Timeline=>Array.Empty<BattleUnitRuntime>();
        public bool TeamSkillAvailable=>Phase==BattlePhase.PlayerCommand&&Boss.IsAlive&&Chaos.IsFull&&!trauma.TeamSkillLocked&&
            (trauma.Phase!=TraumaPhase.ResonantSeal||bossBreak.IsBroken);
        public bool IsChaosComboExecuting => Phase==BattlePhase.TeamSkillWindup||Phase==BattlePhase.TeamSkillImpact||Phase==BattlePhase.TeamSkillRecovery;
        public bool IsAwaitingHealTarget=>Phase==BattlePhase.PlayerCommand&&pendingSkill?.Target==SkillTargetType.SingleAlly;
        public bool IsAutoBattle => false;
        public TraumaCombatState Trauma=>trauma;
        public string LastCombatRuleMessage=>lastCombatRuleMessage;
        public string CollapseResponseMessage=>collapseResponseMessage;
        public bool CanProtectMarkedAlly=>Phase==BattlePhase.PlayerCommand&&trauma.ExecutionMarkActive&&!trauma.ProtectedMarkedAlly&&CanCharacterAct("dark_wizard");
        public string TeamSkillLockReason=>trauma.TeamSkillLocked?"침식으로 카오스 합동기 잠금":trauma.Phase==TraumaPhase.ResonantSeal&&!bossBreak.IsBroken?"보스를 브레이크해야 합니다":"";
        public string TeamSkillDisplayName=>trauma.Phase==TraumaPhase.ResonantSeal?"삼중 봉인진 — 운명의 공명":teamSkill?.DisplayName??"카오스 합동기";
        public bool FinalResonanceCompleted=>finalResonanceCompleted;
        public bool ResonanceSkillPermanentlyUnlocked=>finalResonanceCompleted;
        public string SkillDisplayName(SkillData skill)=>SkillDisplayName(CurrentActor,skill);
        public string SkillDisplayName(BattleUnitRuntime owner,SkillData skill)=>IsTransformedResonanceSkill(owner,skill)?
            "공명하는 흑염":trauma.ErosionActive&&IsKundun(owner)&&IsStrongSkill(skill)?"폭주하는 흑염":skill?.DisplayName??"";
        public bool IsTransformedResonanceSkill(BattleUnitRuntime owner,SkillData skill)=>(trauma.Phase==TraumaPhase.ResonantSeal||ResonanceSkillPermanentlyUnlocked)&&IsKundun(owner)&&IsStrongSkill(skill);
        public bool IsResonanceSkillHighlighted(BattleUnitRuntime owner,SkillData skill)=>resonanceSkillAwaitingUse&&IsTransformedResonanceSkill(owner,skill);
        public int RoundNumber=>roundNumber;
        public bool IsCollapseReenactmentActive=>collapseReenactmentStep>=0;
        public int CollapseReenactmentStep=>collapseReenactmentStep;
        public int CollapseSuccessfulResponses=>collapseSuccessfulResponses;
        public string CollapseReenactmentSequence=>$"{(collapseSuccessfulResponses>0?"✓":"1.")} 붕괴 충격 — 흑기사 · 가드\n{(collapseSuccessfulResponses>1?"✓":"2.")} 낙하 잔해 — 요정 · 회피\n{(collapseSuccessfulResponses>2?"✓":"3.")} 봉인 파동 — 흑마법사 · 패링";
        public int ErosionPulseDamage=>erosionDamageAmplified?CollapseReenactmentRules.AmplifiedErosionDamage:CollapseReenactmentRules.NormalErosionDamage;
        public int RemainingPlayerActions=>Party==null?0:Party.LivingUnits.Count(x=>!actedThisRound.Contains(x.UnitId));
        public bool CanCharacterAct(string unitId){var unit=Party?.Find(unitId);return Phase==BattlePhase.PlayerCommand&&unit!=null&&unit.IsAlive&&!actedThisRound.Contains(unitId);}
        public bool HasActed(string unitId)=>actedThisRound.Contains(unitId);
        public int PendingSkillIndex=>CurrentActor==null||pendingSkill==null?-1:CurrentActor.Skills.ToList().FindIndex(x=>x.Id==pendingSkill.Id);
        public IReadOnlyList<ActiveWeakPointExposure> ActiveWeakPoints=>activeWeakPoints;
        public string SelectedWeakPointInstanceId { get; private set; }
        public SkillData PendingSkill=>pendingSkill;
        public BattleUnitRuntime PendingTarget=>pendingTarget;
        public SkillActiveCommandResult LastSkillTiming=>lastSkillTiming;
        public float SkillTimelineElapsed=>Phase==BattlePhase.PlayerSkillTiming?Mathf.Max(0,(float)(Time.unscaledTimeAsDouble-skillTimelineStart)-PacingProfile.Hold(PacingProfile.SkillGaugeReadyHold)):0;
        public float SkillCursorNormalized=>pendingSkill==null?0:Mathf.Clamp01(SkillTimelineElapsed/Mathf.Max(.001f,pendingActiveCommand.TimingDuration));
        public float SkillImpactRemaining=>pendingSkill==null?0:pendingActiveCommand.ImpactTime-SkillTimelineElapsed;
        public SkillActiveCommandData PendingActiveCommand=>pendingActiveCommand;
        public float? SkillInputOffset=>skillInputOffset;
        public CombatPacingMode PacingMode=>pacingMode;
        public CombatPacingProfile PacingProfile=>ResolvePacingProfile();
        public CombatPresentationQueue NotificationQueue=>notificationQueue;
        public float PhaseElapsed=>phaseElapsed;
        public bool IsTraumaCutscenePaused=>traumaCutscenePaused;
        public int BattleSessionId=>battleSessionId;
        public bool IsSkillGaugeReady=>Phase==BattlePhase.PlayerSkillTiming&&phaseElapsed>=PacingProfile.Hold(PacingProfile.SkillGaugeReadyHold);
        public bool IsReactionGaugeReady=>Phase==BattlePhase.ReactionTiming&&phaseElapsed>=PacingProfile.Hold(PacingProfile.ReactionGaugeReadyHold);
        public float VictoryPresentationDelay=>Mathf.Min(1.8f,PacingProfile.Hold(PacingProfile.BossDefeatedHold+PacingProfile.VictoryPanelDelay));
        public float DefeatPresentationDelay=>PacingProfile.Hold(PacingProfile.DefeatPanelDelay);

        void Awake(){input=GetComponent<ReactionInputController>();trauma=new TraumaCombatState();trauma.Changed+=OnTraumaChanged;RestartBattle();}
        void OnDestroy(){if(trauma!=null)trauma.Changed-=OnTraumaChanged;}
        void OnDisable(){input?.Unbind(this);}
        public void RestartBattle()
        {
            input?.Clear(); input?.Unbind(this);
            battleSessionId++;notificationQueue.Clear();firstTurn=true;patternIndex=0;lastCombatRuleMessage="";collapseResponseMessage="";actedThisRound.Clear();roundNumber=0;resumeBossAfterStagger=false;traumaCutscenePaused=false;traumaCutscenePlayed=false;
            collapseReenactmentStep=-1;erosionBossTurnsElapsed=0;collapseReenactmentUsed=false;erosionDamageAmplified=false;collapseSuccessfulResponses=0;resonanceSkillAwaitingUse=false;finalResonanceCompleted=false;
            phaseElapsed=0;enemyTimelineElapsed=0;reactionTimingStart=0;skillTimelineStart=0;reactionInputTimestamp=0;skillInputTimestamp=0;
            chaosGranted=false;LastChaosEarned=0;bossCancelPending=false;approachCueSent=successCueSent=perfectCueSent=releaseCueSent=impactCueSent=false;
            if(trauma==null)trauma=new TraumaCombatState();trauma.Reset();autoBattle=false;
            activeWeakPoints.Clear();SelectedWeakPointInstanceId=null;weakPointSerial=0;
            CharacterData[] partyData=partyDefinitions!=null&&partyDefinitions.Length==3&&partyDefinitions.All(x=>x!=null)
                ?partyDefinitions.Select(x=>x.ToData()).ToArray()
                :new[]{PrototypePartyData.BlackKnight(),PrototypePartyData.DarkWizard(),PrototypePartyData.Fairy()};
            var units=partyData.Select(x=>new BattleUnitRuntime(x)).ToArray();
            Party=new BattlePartyRuntime(units); Boss=new BattleUnitRuntime(bossDefinition?bossDefinition.ToData():PrototypePartyData.Boss());
            // Party rounds are explicit: every living player acts once, then the boss acts once.
            Chaos=new PartyChaosGaugeRuntime(); rewards=chaosRewards?chaosRewards.ToData():new ChaosRewardTable();
            Chaos.Reset();
            teamSkill=teamSkillDefinition?teamSkillDefinition.ToData():new TeamSkillData();
            teamExecutor=new TeamSkillExecutor(); targetSelector=new BattleTargetSelector(new SeededTargetRandom(targetRandomSeed));
            bossBreak=new BreakGauge(BreakSettings.Default.MaxBreak);
            activePattern=null; CurrentActor=null; ReactionTarget=null; LastReaction=null; selectedReaction=null; reactionInputNormalized=null;
            pendingSkill=null;pendingTarget=null;pendingActiveCommand=SkillActiveCommandData.None;impactApplied=false;actionScheduled=false;
            inputUnlockFrame=Time.frameCount+1;inputSessionId=0;skillTimingSessionId=0;skillInputOffset=null;lastSkillTiming=default;recentOffsets.Clear();reactionInputTime=null;
            WeakPointsChanged?.Invoke();
            Transition(BattlePhase.Initializing);StartPlayerRound();
        }

        void Update()
        {
            if(traumaCutscenePaused)return;
            if(Phase==BattlePhase.PlayerCommand)return;
            float dt=Time.unscaledDeltaTime;phaseElapsed+=dt;
            // Victory/Defeat still need an unscaled presentation clock so the
            // defeat reaction and delayed result/restart panel can complete.
            if(Phase==BattlePhase.Victory||Phase==BattlePhase.Defeat)return;
            if(Phase==BattlePhase.ReactionChoice)return;
            switch(Phase)
            {
                case BattlePhase.TurnSelection:
                    float turnHold=PacingProfile.CurrentActorFocusHold+PacingProfile.BeforeCommandEnableHold+(firstTurn?PacingProfile.BattleStartHold:0);
                    if(phaseElapsed>=PacingProfile.Hold(turnHold))
                    {
                        firstTurn=false;
                        if(CurrentActor==Boss)BeginBossTurn();
                        else Transition(BattlePhase.PlayerCommand);
                    }
                    break;
                case BattlePhase.PlayerActionWindup:
                    float skillLead=PacingProfile.SkillSelectedHold+PacingProfile.SkillBannerMinimumHold+PacingProfile.BeforeSkillGaugeHold;
                    if(phaseElapsed>=Mathf.Max(playerWindup,PacingProfile.Hold(skillLead)))
                    {
                        if(ShouldUseSkillTiming())Transition(BattlePhase.PlayerSkillTiming);
                        else ResolvePlayerSkill();
                    }
                    break;
                case BattlePhase.PlayerSkillTiming:
                    UpdatePlayerSkillTimeline();
                    break;
                case BattlePhase.PlayerActionImpact:
                    float impactHold=Mathf.Max(PacingProfile.AfterSkillImpactHold,PacingProfile.SkillTimingResultHold-PacingProfile.AfterSkillInputFreeze-PacingProfile.BeforeSkillImpactHold);
                    if(phaseElapsed>=Mathf.Max(playerImpactResultHold,PacingProfile.Hold(impactHold)))Transition(BattlePhase.PlayerActionRecovery);break;
                case BattlePhase.PlayerActionRecovery: if(phaseElapsed>=Mathf.Max(playerRecovery,PacingProfile.Hold(PacingProfile.SkillRecoveryHold)))FinishAction();break;
                case BattlePhase.CheckBattleResult: CheckResultAndSelect(); break;
                case BattlePhase.EnemyAttackAnnouncement:
                    if(phaseElapsed>=Mathf.Max(activePattern.AnnouncementDuration,PacingProfile.Hold(PacingProfile.BossTelegraphMinimumHold+PacingProfile.BeforeReactionSelectionHold)))Transition(BattlePhase.ReactionChoice);break;
                case BattlePhase.ReactionChoiceConfirmed:
                    if(phaseElapsed>=Mathf.Max(activePattern.ReactionConfirmDuration,PacingProfile.Hold(PacingProfile.ReactionChoiceConfirmHold)))Transition(BattlePhase.EnemyAttackWindup);break;
                case BattlePhase.EnemyAttackWindup:
                    if(phaseElapsed>=PacingProfile.Hold(PacingProfile.BeforeReactionGaugeHold))Transition(BattlePhase.ReactionTiming);break;
                case BattlePhase.ReactionTiming:
                    enemyTimelineElapsed=Mathf.Max(0,(float)((Time.unscaledTimeAsDouble-reactionTimingStart)*gaugeSpeedMultiplier)-PacingProfile.Hold(PacingProfile.ReactionGaugeReadyHold));
                    UpdateTimelineCues();
                    if(reactionInputNormalized.HasValue)
                    {
                        if(Time.unscaledTimeAsDouble-reactionInputTimestamp>=PacingProfile.Hold(PacingProfile.AfterReactionInputFreeze))ResolveEnemyImpact();
                    }
                    else if(enemyTimelineElapsed>=TimingDuration)ResolveEnemyImpact();break;
                case BattlePhase.EnemyImpact:
                    if(phaseElapsed>=PacingProfile.Hold(PacingProfile.AfterBossImpactHold))Transition(BattlePhase.ReactionResult);break;
                case BattlePhase.ReactionResult:
                    float result=LastReaction.HasValue&&LastReaction.Value.Timing==TimingResult.Perfect?
                        activePattern.PerfectResultDisplayDuration:activePattern.ResultDisplayDuration;
                    if(phaseElapsed>=Mathf.Max(result,PacingProfile.Hold(PacingProfile.ReactionResultHold)))
                    {
                        notificationQueue.Tick(dt);
                        if(notificationQueue.Count==0)Transition(BattlePhase.EnemyRecovery);
                    }
                    break;
                case BattlePhase.EnemyRecovery: if(phaseElapsed>=Mathf.Max(activePattern.RecoveryDuration,PacingProfile.Hold(PacingProfile.EnemyRecoveryHold)))FinishAction();break;
                case BattlePhase.TeamSkillWindup: if(phaseElapsed>=teamWindup) ResolveTeamSkill(); break;
                case BattlePhase.TeamSkillImpact: Transition(BattlePhase.TeamSkillRecovery); break;
                case BattlePhase.TeamSkillRecovery: if(phaseElapsed>=teamRecovery){teamExecutor.Complete();Debug.Log("[ChaosCombo] Execution completed.");TeamSkillCompleted?.Invoke();FinishAction();} break;
                case BattlePhase.Stagger: if(phaseElapsed>=Mathf.Max(.8f,PacingProfile.Hold(PacingProfile.BreakResultHold)))CompleteStagger();break;
            }
        }

        void StartPlayerRound()
        {
            if(CheckBattleEnd())return;
            roundNumber++;actedThisRound.Clear();CurrentActor=null;actionScheduled=false;
            foreach(var unit in Party.Units)unit.TickCooldowns();
            CurrentActorChanged?.Invoke(null);TurnOrderChanged?.Invoke();
            Transition(BattlePhase.PlayerCommand);
        }
        void BeginBossTurn()
        {
            if(bossCancelPending){bossCancelPending=false;resumeBossAfterStagger=true;Boss.SetStaggered(true);Transition(BattlePhase.Stagger);return;}
            resumeBossAfterStagger=false;
            bool collapseTrigger=!collapseReenactmentUsed&&(Boss.CurrentHp<=Mathf.CeilToInt(Boss.MaxHp*.1f)||trauma.ErosionActive&&erosionBossTurnsElapsed>=1);
            if(collapseTrigger){collapseReenactmentUsed=true;collapseReenactmentStep=0;}
            if(IsCollapseReenactmentActive)
            {
                ReactionTarget=Party.Find(CollapseReenactmentRules.TargetId(collapseReenactmentStep));
                activePattern=CollapseReenactmentRules.Pattern(collapseReenactmentStep);
                lastCombatRuleMessage=$"붕괴의 재현 {collapseReenactmentStep+1}/3 — 과거의 실패를 순서대로 재현합니다.";
            }
            else
            {
                ReactionTarget=targetSelector.SelectEnemyTarget(Party);
                activePattern=NextPattern();
            }
            selectedReaction=null;reactionInputTime=null;reactionInputNormalized=null;LastReaction=null;LastChaosEarned=0;
            enemyTimelineElapsed=0;impactApplied=false;chaosGranted=false;
            approachCueSent=successCueSent=perfectCueSent=releaseCueSent=impactCueSent=false;
            Transition(BattlePhase.EnemyAttackAnnouncement);
        }
        public bool SelectSkill(string skillId)
        {
            var owners=Party?.LivingUnits.Where(x=>x.Skills.Any(s=>s.Id==skillId)).ToArray();
            if(owners==null||owners.Length!=1){Debug.LogError($"[BattleBinding] SkillId의 소유자를 고유하게 찾을 수 없습니다: {skillId}");return false;}
            return SelectSkill(owners[0].UnitId,skillId);
        }
        public bool SelectSkill(string actorId,string skillId)
        {
            if(Phase!=BattlePhase.PlayerCommand||!CanCharacterAct(actorId))return false;
            var actor=Party.Find(actorId);var skill=actor.Skills.FirstOrDefault(x=>x.Id==skillId);
            if(skill==null){Debug.LogError($"[BattleBinding] Skill owner mismatch: Actor={actorId}, Skill={skillId}");return false;}
            if(!actor.CanUse(skill))return false;
            CurrentActor=actor;CurrentActorChanged?.Invoke(CurrentActor);
            pendingSkill=skill;pendingActiveCommand=ResolveActiveCommand(skill);pendingTarget=skill.Target==SkillTargetType.Boss?Boss:null;impactApplied=false;
            if(IsTransformedResonanceSkill(actor,skill))resonanceSkillAwaitingUse=false;
            skillInputOffset=null;lastSkillTiming=default;skillSuccessCue=skillPerfectCue=false;
            SkillUsed?.Invoke(CurrentActor.UnitId,CurrentActor.Skills.ToList().FindIndex(x=>x.Id==skill.Id));
            if(skill.Target==SkillTargetType.SingleAlly) return true;
            Transition(BattlePhase.PlayerActionWindup);return true;
        }
        public bool SelectHealTarget(string unitId)
        {
            if(Phase!=BattlePhase.PlayerCommand||pendingSkill==null||pendingSkill.Target!=SkillTargetType.SingleAlly)return false;
            var target=Party.Find(unitId);if(!targetSelector.IsValidHealTarget(Party,target))return false;
            pendingTarget=target;Transition(BattlePhase.PlayerActionWindup);return true;
        }
        void ResolvePlayerSkill()
        {
            if(impactApplied)return;impactApplied=true;
            var command=pendingActiveCommand;
            SkillTimingGrade grade=ShouldUseSkillTiming()?command.Judge(skillInputOffset):SkillTimingGrade.Normal;
            lastSkillTiming=new SkillActiveCommandResult{SkillId=pendingSkill.Id,ActorId=CurrentActor.UnitId,TimingGrade=grade,
                InputOffset=skillInputOffset??0,InputRecorded=skillInputOffset.HasValue,SessionId=skillTimingSessionId,
                DamageMultiplier=command.DamageMultiplier(grade),BreakMultiplier=command.BreakMultiplier(grade),
                PerfectBonusType=grade==SkillTimingGrade.Perfect?command.PerfectBonusType:PerfectBonusType.None,
                PerfectBonusValue=grade==SkillTimingGrade.Perfect?command.PerfectBonusValue:0};
            bool transformedResonanceSkill=IsTransformedResonanceSkill(CurrentActor,pendingSkill);
            if(IsKundun(CurrentActor)&&IsStrongSkill(pendingSkill)&&!transformedResonanceSkill)
            {
                int gained=trauma.AddErosion(25);
                if(gained>0)AnnounceTrauma($"강력한 스킬 사용 — 침식 +{gained}");
            }
            if(transformedResonanceSkill)foreach(var ally in Party.LivingUnits)ally.Heal(60);
            if(pendingSkill.Effect==SkillEffectType.Heal)
            {
                int heal=Mathf.RoundToInt(pendingSkill.Amount*lastSkillTiming.DamageMultiplier);
                if(lastSkillTiming.PerfectBonusType==PerfectBonusType.BonusHeal)heal+=Mathf.RoundToInt(pendingSkill.Amount*lastSkillTiming.PerfectBonusValue);
                pendingTarget.Heal(heal);
            }
            else
            {
                var weak=activeWeakPoints.FirstOrDefault(x=>x.instanceId==SelectedWeakPointInstanceId&&x.isTargetable)
                    ??activeWeakPoints.FirstOrDefault(x=>x.isTargetable);
                float erosionMultiplier=trauma.ErosionActive&&IsKundun(CurrentActor)&&!transformedResonanceSkill?1.3f:1f;
                int damage=Mathf.RoundToInt(pendingSkill.Amount*lastSkillTiming.DamageMultiplier*erosionMultiplier*(weak?.damageMultiplier??1f));
                if(lastSkillTiming.PerfectBonusType==PerfectBonusType.ExtraDamage)damage+=Mathf.RoundToInt(pendingSkill.Amount*lastSkillTiming.PerfectBonusValue);
                if(lastSkillTiming.PerfectBonusType==PerfectBonusType.ExtraHit)damage+=Mathf.RoundToInt(pendingSkill.Amount*lastSkillTiming.PerfectBonusValue);
                bool resonanceSkill=IsTransformedResonanceSkill(CurrentActor,pendingSkill);
                if(resonanceSkill)damage=Mathf.Min(damage,Mathf.Max(0,Boss.CurrentHp-1));
                ApplyBossDamage(damage,weak!=null||resonanceSkill?DamageType.WeakPoint:DamageType.Normal,weak!=null||resonanceSkill,false);
                int breakDamage=resonanceSkill?bossBreak.CurrentBreak:Mathf.RoundToInt(pendingSkill.BreakDamage*lastSkillTiming.BreakMultiplier*(weak?.breakMultiplier??1f));
                if(lastSkillTiming.PerfectBonusType==PerfectBonusType.ExtraBreakDamage)breakDamage+=Mathf.RoundToInt(pendingSkill.BreakDamage*lastSkillTiming.PerfectBonusValue);
                ApplyBossBreak(breakDamage);
                if(weak!=null)RemoveWeakPoint(weak.instanceId,WeakPointExposureState.Consumed);
                if(resonanceSkill)
                {
                    Chaos.AddChaos(Chaos.Max-Chaos.Current,ReactionType.Parry,CurrentActor.UnitId,TimingResult.Perfect);
                    lastCombatRuleMessage="공명하는 흑염 — 약점 관통 / 브레이크 / 카오스 합동기 준비";ResonanceSkillResolved?.Invoke();
                }
            }
            if(trauma.ErosionActive&&IsKundun(CurrentActor)&&IsStrongSkill(pendingSkill)&&!transformedResonanceSkill&&CurrentActor.IsAlive)
            {
                int recoil=Mathf.Max(1,Mathf.RoundToInt(CurrentActor.MaxHp*.035f));
                ApplyDamage(CurrentActor.UnitId,CurrentActor,recoil,DamageType.Normal,false,false,false);
                lastCombatRuleMessage=$"침식 스킬 반동 — 흑마법사 체력 -{recoil}";
            }
            PlayerSkillImpact?.Invoke();PlayerSkillTimingResolved?.Invoke(lastSkillTiming);
            Transition(BattlePhase.PlayerActionImpact);
        }
        SkillActiveCommandData ResolveActiveCommand(SkillData skill)
        {
            var definition=activeCommandDefinitions?.FirstOrDefault(x=>x&&x.SkillId==skill.Id);
            var command=definition?definition.ToActiveCommand():skill.ActiveCommand;
            return trauma.ErosionActive&&IsKundun(CurrentActor)&&!IsTransformedResonanceSkill(CurrentActor,skill)?command.WithScaledWindows(trauma.TimingWindowScale):command;
        }
        bool ShouldUseSkillTiming()=>pendingSkill!=null&&pendingActiveCommand.Type==ActiveCommandType.SingleTiming&&!autoBattle;
        void UpdatePlayerSkillTimeline()
        {
            float elapsed=SkillTimelineElapsed;var command=pendingActiveCommand;
            if(!skillSuccessCue&&elapsed>=command.ImpactTime+command.SuccessWindowStart){skillSuccessCue=true;PlayerSkillSuccessWindowEntered?.Invoke();}
            if(!skillPerfectCue&&elapsed>=command.ImpactTime+command.PerfectWindowStart){skillPerfectCue=true;PlayerSkillPerfectWindowEntered?.Invoke();}
            if(skillInputOffset.HasValue)
            {
                float hold=PacingProfile.Hold(PacingProfile.AfterSkillInputFreeze+PacingProfile.BeforeSkillImpactHold);
                if(Time.unscaledTimeAsDouble-skillInputTimestamp>=hold)ResolvePlayerSkill();
            }
            else if(!impactApplied&&elapsed>=command.ImpactTime)ResolvePlayerSkill();
        }
        public bool SubmitPlayerSkillTimingInput()
        {
            if(Phase!=BattlePhase.PlayerSkillTiming||!IsSkillGaugeReady||skillInputOffset.HasValue||Time.frameCount<=inputUnlockFrame||Time.unscaledTimeAsDouble<inputUnlockTime)return false;
            skillInputOffset=SkillTimelineElapsed-pendingActiveCommand.ImpactTime;input.Unbind(this);
            skillInputTimestamp=Time.unscaledTimeAsDouble;
            var c=pendingActiveCommand;var grade=c.Judge(skillInputOffset);
            PlayerSkillInputRecorded?.Invoke(new SkillActiveCommandResult{SkillId=pendingSkill.Id,ActorId=CurrentActor.UnitId,TimingGrade=grade,
                InputOffset=skillInputOffset.Value,InputRecorded=true,SessionId=skillTimingSessionId,DamageMultiplier=c.DamageMultiplier(grade),
                BreakMultiplier=c.BreakMultiplier(grade),PerfectBonusType=grade==SkillTimingGrade.Perfect?c.PerfectBonusType:PerfectBonusType.None,PerfectBonusValue=c.PerfectBonusValue});
            return true;
        }
        public void NotifyPlayerAnimationImpact(){if(Phase==BattlePhase.PlayerActionWindup&&!ShouldUseSkillTiming())ResolvePlayerSkill();}
        public bool ChooseReaction(ReactionType reaction)
        {
            if(Phase!=BattlePhase.ReactionChoice||selectedReaction.HasValue)return false;
            PlayerReactionOptions option=reaction==ReactionType.Guard?PlayerReactionOptions.Guard:
                reaction==ReactionType.Dodge?PlayerReactionOptions.Dodge:PlayerReactionOptions.Parry;
            if((activePattern.AllowedReactions&option)==0)return false;
            selectedReaction=reaction;reactionInputNormalized=null;reactionInputTime=null;Transition(BattlePhase.ReactionChoiceConfirmed);return true;
        }
        public bool SubmitTimingInput()
        {
            if(Phase!=BattlePhase.ReactionTiming||!IsReactionGaugeReady||!selectedReaction.HasValue||reactionInputNormalized.HasValue)return false;
            float normalized=TimingNormalizedPosition;reactionInputNormalized=normalized;
            TimingResult timing=EvaluateReactionTiming(selectedReaction.Value,normalized);
            reactionInputTime=MapTimingToPatternTime(selectedReaction.Value,timing);
            reactionInputTimestamp=Time.unscaledTimeAsDouble;
            ReactionTimingSubmitted?.Invoke(selectedReaction.Value,normalized,timing);Emit(ReactionPresentationCue.PlayerInput);input.Unbind(this);return true;
        }
        public TimingResult EvaluateReactionTiming(ReactionType reaction,float normalized)
        {
            if(IsCollapseReenactmentActive&&reaction==CollapseReenactmentRules.RecommendedReaction(collapseReenactmentStep))
            {
                if(normalized>=.48f&&normalized<=.78f)return TimingResult.Perfect;
                return normalized>=.18f&&normalized<=.94f?TimingResult.Success:TimingResult.Miss;
            }
            TimingResult timing=reactionTimingConfig?reactionTimingConfig.Evaluate(reaction,normalized):TimingResult.Success;
            if(trauma.ResonanceTimingBoostAvailable)
            {
                if(timing==TimingResult.Miss&&InsideScaledWindow(normalized,reaction,1.25f))timing=TimingResult.Success;
                trauma.ConsumeResonanceTimingBoost();
                return timing;
            }
            if(trauma.TimingPenaltyActive&&(timing==TimingResult.Success||timing==TimingResult.Perfect)&&!InsideErodedWindow(normalized,reaction))return TimingResult.Miss;
            return timing;
        }
        float MapTimingToPatternTime(ReactionType reaction,TimingResult timing)
        {
            if(timing==TimingResult.Miss)return 0f;
            float successStart,successEnd,perfectStart,perfectEnd;ReactionGaugeMapping.GetWindows(activePattern,reaction,out successStart,out successEnd,out perfectStart,out perfectEnd);
            float offset=timing==TimingResult.Perfect?(perfectStart+perfectEnd)*.5f:(successStart+successEnd)*.5f;
            return activePattern.ImpactTime+offset;
        }
        public void SetAutoBattle(bool value){if(autoBattle){autoBattle=false;AutoBattleChanged?.Invoke(false);}}
        void OnReactionPointer()
        {
            if(!IsReactionInputActive||Time.frameCount<=inputUnlockFrame)return;
            SubmitTimingInput();
        }
        void ResolveEnemyImpact()
        {
            if(impactApplied)return;impactApplied=true;input.Unbind(this);
            ReactionOutcome result=!reactionInputTime.HasValue?
                new ReactionOutcome(ReactionType.Guard,TimingResult.NoInput,activePattern.TotalDamage,0):
                EnemyReactionResolver.Resolve(activePattern,selectedReaction.Value,reactionInputTime.Value);
            result=ApplyPatternRules(result);
            bool success=result.Timing==TimingResult.Success||result.Timing==TimingResult.Perfect;
            bool collapseResponseSuccess=IsCollapseReenactmentActive&&success&&selectedReaction==CollapseReenactmentRules.RecommendedReaction(collapseReenactmentStep);
            bool failedDodgeOnly=!success&&activePattern.AllowedReactions==PlayerReactionOptions.Dodge;
            if(failedDodgeOnly)
            {
                // Dodge-only area attacks punish a missed/no reaction across the whole party.
                foreach(var unit in Party.LivingUnits.ToArray())
                    ApplyDamage(CurrentActor?.UnitId??"boss",unit,result.ReceivedDamage,DamageType.Normal,false,false,result.ReceivedDamage==0);
                lastCombatRuleMessage="회피 실패 — 모든 캐릭터가 피해를 받았습니다.";
            }
            else if(ReactionTarget!=null&&ReactionTarget.IsAlive)ApplyDamage(CurrentActor?.UnitId??"boss",ReactionTarget,result.ReceivedDamage,
                success?DamageType.Guarded:DamageType.Normal,false,false,result.ReceivedDamage==0);
            ApplyBossDamage(result.CounterDamage,DamageType.Reflected,false,false);ApplyBossBreak(result.BreakDamage);
            LastReaction=result;GrantChaosOnce(result);
            bool exposed=success&&IsRecommendedReaction(result.ResolvedReaction)&&(!IsCollapseReenactmentActive||collapseReenactmentStep==0);
            if(result.Timing==TimingResult.Perfect&&!IsCollapseReenactmentActive)ApplyBossBreak(bossBreak.CurrentBreak);
            if(exposed)CreateWeakPoint(result.ResolvedReaction);
            if(collapseResponseSuccess)
            {
                collapseSuccessfulResponses++;
                CollapseResponseSucceeded?.Invoke(collapseReenactmentStep);
                if(collapseSuccessfulResponses==1)AnnounceTrauma("고립의 장벽 균열 1/3 — 동료의 목소리가 들리기 시작한다.");
                else if(collapseSuccessfulResponses==2)AnnounceTrauma("고립의 장벽 균열 2/3 — 검은 장벽 일부가 붕괴한다.");
                else
                {
                    if(trauma.TryOvercomeCollapse(collapseSuccessfulResponses)){erosionDamageAmplified=false;UnlockResonanceSkills();}
                    AnnounceTrauma("고립의 장벽 개방 — 공명 조건 충족 / 극복 단계 진입");
                }
            }
            if(!success)
            {
                int gained=trauma.AddErosion(20);
                if(gained>0)AnnounceTrauma($"방어 대응 실패 — 침식 +{gained}");
                if(IsCollapseReenactmentActive)
                {
                    erosionDamageAmplified=true;
                    lastCombatRuleMessage=$"붕괴의 재현 대응 실패 — 파티 전체 침식 증폭 피해 {CollapseReenactmentRules.AmplifiedErosionDamage}";
                }
                if(!traumaCutscenePlayed&&activePattern.PatternId=="ground_shockwave"&&TraumaCutsceneRequested!=null)
                {
                    // A battle session may show the trauma dialogue/video only once.
                    // Mark it before invoking so a re-entrant callback cannot request it again.
                    traumaCutscenePlayed=true;traumaCutscenePaused=true;input?.Unbind(this);TraumaCutsceneRequested.Invoke();
                }
            }
            bool transformed=activePattern.PatternId=="seal_chain"&&result.ResolvedReaction==ReactionType.Parry&&success&&trauma.TryTransform(true);
            if(transformed){erosionDamageAmplified=false;UnlockResonanceSkills();AnnounceTrauma("보호 선택 + 사슬 패링 성공 — 공명의 봉인으로 변화 / 공명 수호진 해금");}
            if(bossBreak.IsBroken)notificationQueue.Enqueue(new CombatPresentationNotification(CombatNotificationType.Break,"BREAK",PacingProfile.Hold(PacingProfile.BreakResultHold)));
            if(exposed)notificationQueue.Enqueue(new CombatPresentationNotification(CombatNotificationType.WeaknessExposure,"WEAKNESS EXPOSED",PacingProfile.Hold(PacingProfile.WeaknessExposureHold)));
            if(Chaos.IsFull)notificationQueue.Enqueue(new CombatPresentationNotification(CombatNotificationType.ChaosReady,"CHAOS READY",PacingProfile.Hold(PacingProfile.ChaosReadyHold)));
            Transition(BattlePhase.EnemyImpact);ReactionResolved?.Invoke(result);
        }
        void GrantChaosOnce(ReactionOutcome outcome)
        {
            if(chaosGranted)return;chaosGranted=true;
            bool success=outcome.Timing==TimingResult.Success||outcome.Timing==TimingResult.Perfect;
            LastChaosEarned=!success?0:activePattern.PatternId=="heavy_smash"&&outcome.ResolvedReaction==ReactionType.Guard?15:
                activePattern.PatternId=="ground_shockwave"&&outcome.ResolvedReaction==ReactionType.Dodge?20:
                activePattern.PatternId=="seal_chain"&&outcome.ResolvedReaction==ReactionType.Parry?30:0;
            if(outcome.Timing==TimingResult.Perfect)LastChaosEarned=Mathf.Max(10,LastChaosEarned);
            Chaos.AddChaos(LastChaosEarned,outcome.ResolvedReaction,ReactionTarget?.UnitId??"",outcome.Timing);
            if(LastChaosEarned>0)Emit(ReactionPresentationCue.ChaosGain);
        }
        public bool StartTeamSkill()
        {
            if(!TeamSkillAvailable||!teamExecutor.Start(Chaos,teamSkill,Party.LivingUnits.Count(),Boss.IsAlive))return false;
            pendingSkill=null;impactApplied=false;Debug.Log("[ChaosCombo] Execution started.");TeamSkillStarted?.Invoke();Transition(BattlePhase.TeamSkillWindup);return true;
        }
        public void CompleteTraumaCutscene(){if(!traumaCutscenePaused)return;trauma.ActivateErosion();lastCombatRuleMessage="침식 100 — 카오스 합동기 잠금 / 방어 판정 축소 / 흑마법사 스킬 변질";traumaCutscenePaused=false;TraumaCutsceneCompleted?.Invoke();}
        public bool ProtectMarkedAlly()
        {
            if(!CanProtectMarkedAlly||!trauma.ProtectMarkedAlly())return false;
            CurrentActor=Party.Find("dark_wizard");CurrentActorChanged?.Invoke(CurrentActor);
            lastCombatRuleMessage="공격 기회를 포기하고 처형 표식 동료를 보호했다.";
            pendingSkill=null;actionScheduled=true;actedThisRound.Add(CurrentActor.UnitId);
            if(RemainingPlayerActions<=0){CurrentActor=Boss;CurrentActorChanged?.Invoke(Boss);Transition(BattlePhase.TurnSelection);}
            else{CurrentActor=null;CurrentActorChanged?.Invoke(null);Transition(BattlePhase.PlayerCommand);}
            return true;
        }
        void ResolveTeamSkill()
        {
            if(!teamExecutor.ApplyImpact())return;
            bool finalResonance=trauma.Phase==TraumaPhase.ResonantSeal&&bossBreak.IsBroken;
            int damage=finalResonance?Boss.CurrentHp:teamSkill.Damage;
            ApplyBossDamage(damage,DamageType.ChaosCombo,false,true);ApplyBossBreak(teamSkill.BreakDamage);
            if(finalResonance)
            {
                finalResonanceCompleted=true;
                lastCombatRuleMessage="삼중 봉인진 — 운명의 공명 / 검붉은 재앙 봉인 완료";
            }
            Debug.Log($"[ChaosCombo] {TeamSkillDisplayName} damage applied: {damage}");
            Transition(BattlePhase.TeamSkillImpact);TeamSkillImpact?.Invoke();
        }
        void FinishAction()
        {
            bool completedBossAction=CurrentActor==Boss;
            bool completedTeamSkill=Phase==BattlePhase.TeamSkillRecovery;
            if(!actionScheduled){if(pendingSkill!=null&&CurrentActor!=null)CurrentActor.StartCooldown(pendingSkill);actionScheduled=true;}
            if(completedBossAction&&(!IsCollapseReenactmentActive||collapseReenactmentStep==CollapseReenactmentRules.StepCount-1))TickWeakPoints();
            if(completedBossAction&&(trauma.ErosionActive||erosionDamageAmplified))
                foreach(var unit in Party.LivingUnits.ToArray())ApplyDamage(Boss.UnitId,unit,ErosionPulseDamage,DamageType.Normal,false,false,false);
            if(CheckBattleEnd())return;
            if(completedBossAction&&IsCollapseReenactmentActive)
            {
                collapseReenactmentStep++;
                if(collapseReenactmentStep<CollapseReenactmentRules.StepCount)
                {
                    BeginBossTurn();
                    return;
                }
                collapseReenactmentStep=-1;
            }
            if(completedBossAction&&trauma.ErosionActive)erosionBossTurnsElapsed++;
            if(completedTeamSkill){CurrentActor=null;Transition(BattlePhase.PlayerCommand);return;}
            if(completedBossAction){StartPlayerRound();return;}
            if(CurrentActor!=null)actedThisRound.Add(CurrentActor.UnitId);
            pendingSkill=null;pendingTarget=null;selectedReaction=null;reactionInputTime=null;LastReaction=null;
            if(RemainingPlayerActions<=0){CurrentActor=Boss;CurrentActorChanged?.Invoke(Boss);Transition(BattlePhase.TurnSelection);}
            else{CurrentActor=null;CurrentActorChanged?.Invoke(null);Transition(BattlePhase.PlayerCommand);}
        }
        void CreateWeakPoint(ReactionType reaction)
        {
            var type=reaction==ReactionType.Guard?WeakPointType.Arm:reaction==ReactionType.Dodge?WeakPointType.Side:WeakPointType.Core;
            string weakPointId=type.ToString().ToLowerInvariant();
            string targetId=Boss?.UnitId??"boss";
            var existing=activeWeakPoints.FirstOrDefault(x=>x.targetId==targetId&&x.weakPointId==weakPointId);
            if(existing!=null)
            {
                existing.remainingTurns=weakPointLifetimeTurns;existing.stackCount=Mathf.Min(maxWeakPointStack,existing.stackCount+1);
                existing.state=existing.isSelected?WeakPointExposureState.Selected:WeakPointExposureState.Active;WeakPointsChanged?.Invoke();WeakPointExposed?.Invoke(existing);return;
            }
            if(activeWeakPoints.Count>=Mathf.Max(1,maxActiveWeakPoints))
            {
                if(weakPointOverflowPolicy==WeakPointOverflowPolicy.RejectNewest)return;
                RemoveWeakPoint(activeWeakPoints.OrderBy(x=>x.createdOrder).First().instanceId,WeakPointExposureState.Expired);
            }
            int order=++weakPointSerial;
            var exposure=new ActiveWeakPointExposure{
                instanceId=$"{targetId}:{weakPointId}",targetId=targetId,weakPointId=weakPointId,
                displayName=type==WeakPointType.Core?$"코어 노출 {order}":type==WeakPointType.Arm?$"팔 노출 {order}":$"측면 노출 {order}",
                sourceReaction=reaction,weakPointType=type,remainingTurns=weakPointLifetimeTurns,stackCount=1,
                damageMultiplier=1.25f,
                breakMultiplier=reaction==ReactionType.Parry?1.3f:1.15f,
                isTargetable=true,createdOrder=order,state=WeakPointExposureState.Active};
            activeWeakPoints.Add(exposure);WeakPointsChanged?.Invoke();WeakPointExposed?.Invoke(exposure);
        }
        void TickWeakPoints()
        {
            for(int i=activeWeakPoints.Count-1;i>=0;i--)
            {
                activeWeakPoints[i].remainingTurns--;
                if(activeWeakPoints[i].remainingTurns<=0)RemoveWeakPoint(activeWeakPoints[i].instanceId,WeakPointExposureState.Expired,false);
            }
            WeakPointsChanged?.Invoke();
        }
        void RemoveWeakPoint(string instanceId,WeakPointExposureState terminal,bool notify=true)
        {
            int index=activeWeakPoints.FindIndex(x=>x.instanceId==instanceId);if(index<0)return;
            activeWeakPoints[index].state=terminal;activeWeakPoints.RemoveAt(index);
            if(SelectedWeakPointInstanceId==instanceId)SelectedWeakPointInstanceId=null;
            if(notify)WeakPointsChanged?.Invoke();
        }
        public bool SelectWeakPoint(string instanceId)
        {
            var selected=activeWeakPoints.FirstOrDefault(x=>x.instanceId==instanceId&&x.isTargetable);
            if(selected==null||Phase==BattlePhase.Victory||Phase==BattlePhase.Defeat)return false;
            SelectedWeakPointInstanceId=instanceId;
            foreach(var point in activeWeakPoints){point.isSelected=point==selected;point.state=point==selected?WeakPointExposureState.Selected:WeakPointExposureState.Active;}
            WeakPointsChanged?.Invoke();return true;
        }
        void CheckResultAndSelect()
        {
            if(CheckBattleEnd())return;
            if(Boss.IsStaggered){Transition(BattlePhase.Stagger);return;}
            if(CurrentActor==Boss)StartPlayerRound();else Transition(BattlePhase.PlayerCommand);
        }
        bool CheckBattleEnd()
        {
            if(!Boss.IsAlive){Transition(BattlePhase.Victory);return true;}
            if(Party.IsDefeated){Transition(BattlePhase.Defeat);return true;}
            return false;
        }
        void ApplyBossDamage(int damage,DamageType type=DamageType.Normal,bool weakPoint=false,bool chaosCombo=false)
        {
            ApplyDamage(CurrentActor?.UnitId??"party",Boss,damage,type,weakPoint,chaosCombo,damage<=0);
        }
        void ApplyDamage(string sourceId,BattleUnitRuntime target,int damage,DamageType type,bool weakPoint,bool chaosCombo,bool miss)
        {
            if(target==null)return;
            int applied=Mathf.Clamp(damage,0,target.CurrentHp);
            if(applied>0)target.ApplyDamage(applied);
            DamageApplied?.Invoke(new DamageResult{
                sourceId=sourceId,targetId=target.UnitId,amount=applied,damageType=type,
                isCritical=type==DamageType.Critical,isWeakPoint=weakPoint,isChaosCombo=chaosCombo,
                isGuarded=type==DamageType.Guarded,isBlocked=applied==0&&!miss,isMiss=miss,
                remainingHP=target.CurrentHp,maxHP=target.MaxHp});
        }
        void ApplyBossBreak(int damage)
        {
            if(damage<=0||Boss.IsStaggered)return;bossBreak.ApplyBreakDamage(damage);
            if(bossBreak.IsBroken){bossCancelPending=true;Boss.SetStaggered(true);}
        }
        public void CompleteStagger()
        {
            if(Phase!=BattlePhase.Stagger)return;Boss.SetStaggered(false);bossBreak.Restore();
            bossCancelPending=false;bool resumeBoss=resumeBossAfterStagger;resumeBossAfterStagger=false;
            if(resumeBoss)BeginBossTurn();else StartPlayerRound();
        }
        void Transition(BattlePhase next)
        {
            var previous=Phase;Phase=next;phaseElapsed=0;input?.Unbind(this);
            if(next==BattlePhase.PlayerActionWindup)PlayerSkillWindupStarted?.Invoke(pendingSkill);
            if(next==BattlePhase.PlayerSkillTiming)
            {
                skillTimingSessionId++;skillTimelineStart=Time.unscaledTimeAsDouble;inputUnlockFrame=Time.frameCount;
                inputUnlockTime=Time.unscaledTimeAsDouble+PacingProfile.Hold(PacingProfile.MinimumInputLockDuration);
                skillInputOffset=null;skillSuccessCue=skillPerfectCue=false;input.Bind(this,()=>SubmitPlayerSkillTimingInput());
                PlayerSkillTimingStarted?.Invoke(pendingSkill);
            }
            if(next==BattlePhase.PlayerActionRecovery)PlayerSkillRecoveryStarted?.Invoke();
            if(next==BattlePhase.EnemyAttackWindup)enemyTimelineElapsed=0;
            if(next==BattlePhase.ReactionTiming){inputSessionId++;reactionTimingStart=Time.unscaledTimeAsDouble;
                inputUnlockFrame=Time.frameCount;inputUnlockTime=Time.unscaledTimeAsDouble+PacingProfile.Hold(PacingProfile.MinimumInputLockDuration);
                input.Bind(this,OnReactionPointer);Emit(ReactionPresentationCue.ReactionReady);}
            if(next==BattlePhase.EnemyRecovery)Emit(ReactionPresentationCue.AttackRecovery);
            PhaseChanged?.Invoke(previous,next);
        }
        void UpdateTimelineCues()
        {
            if(!selectedReaction.HasValue)return;
            var map=GaugeLayout;
            float lead=reactionPresentation?reactionPresentation.SuccessApproachLeadTime:.22f;
            if(!approachCueSent&&enemyTimelineElapsed>=activePattern.ImpactTime+
                WindowStart(selectedReaction.Value)-lead){approachCueSent=true;Emit(ReactionPresentationCue.SuccessWindowApproach);}
            if(!successCueSent&&map.Cursor>=map.SuccessStart){successCueSent=true;Emit(ReactionPresentationCue.SuccessWindowEnter);}
            if(!perfectCueSent&&map.Cursor>=map.PerfectStart){perfectCueSent=true;Emit(ReactionPresentationCue.PerfectWindowEnter);}
            float release=reactionPresentation?reactionPresentation.ReleaseNormalizedTime:.72f;
            if(!releaseCueSent&&map.Cursor>=release){releaseCueSent=true;Emit(ReactionPresentationCue.AttackReleased);}
            if(!impactCueSent&&map.Cursor>=map.Impact){impactCueSent=true;Emit(ReactionPresentationCue.AttackImpact);}
        }
        float WindowStart(ReactionType reaction)
        {
            float a,b,c,d;ReactionGaugeMapping.GetWindows(activePattern,reaction,out a,out b,out c,out d);return a;
        }
        void Emit(ReactionPresentationCue cue)=>PresentationCue?.Invoke(cue);
        CombatPacingProfile ResolvePacingProfile()
        {
            CombatPacingProfile selected=pacingMode==CombatPacingMode.Fast?fastPacingProfile:
                pacingMode==CombatPacingMode.Normal?normalPacingProfile:presentationPacingProfile;
            if(selected)return selected;
            if(!runtimePacingProfile||runtimePacingProfile.ProfileName!=pacingMode.ToString())
                runtimePacingProfile=CombatPacingProfile.CreateRuntime(pacingMode);
            return runtimePacingProfile;
        }
        public void SetPacingMode(CombatPacingMode mode)
        {
            if(pacingMode==mode)return;
            pacingMode=mode;runtimePacingProfile=null;
        }
        EnemyAttackPattern NextPattern()
        {
            EnemyAttackPattern result;
            if(enemyPatterns!=null&&enemyPatterns.Count(x=>x)>=3)
            {
                var valid=enemyPatterns.Where(x=>x).ToArray();result=valid[patternIndex%valid.Length].ToCorePattern();
            }
            else result=BuiltInPattern(patternIndex%3);
            patternIndex++;return result;
        }
        static EnemyAttackPattern BuiltInPattern(int index)
        {
            if(index==1)return new EnemyAttackPattern("ground_shockwave","지면 충격파",110,1.2f,1.3f,1.2f,.5f,.5f,.9f,1.1f,2,
                PlayerReactionOptions.Dodge,25,-.55f,.05f,25,-.1f,.03f,45,-.36f,.12f,-.12f,.05f,-.05f,.02f,0,-.02f,.01f,0,0);
            if(index==2)return new EnemyAttackPattern("seal_chain","봉인 사슬",180,1.2f,1.3f,1.2f,.5f,.5f,.9f,1.1f,1,
                PlayerReactionOptions.Guard|PlayerReactionOptions.Dodge|PlayerReactionOptions.Parry,0,-.6f,.08f,50,-.12f,.04f,70,-.25f,.08f,-.08f,.03f,-.2f,.08f,150,-.08f,.04f,240,0);
            return DefaultPattern();
        }
        static EnemyAttackPattern DefaultPattern()=>new EnemyAttackPattern("heavy_smash","중량 내려찍기",160,1.2f,1.3f,1.2f,.5f,.5f,.8f,1.1f,1,
            PlayerReactionOptions.Guard|PlayerReactionOptions.Dodge|PlayerReactionOptions.Parry,
            0,-.7f,.1f,75,-.15f,.05f,90,-.3f,.1f,-.1f,.05f,-.08f,.035f,20,-.025f,.015f,35,0);

        ReactionOutcome ApplyPatternRules(ReactionOutcome outcome)
        {
            bool success=outcome.Timing==TimingResult.Success||outcome.Timing==TimingResult.Perfect;
            if(!success)return outcome;
            if(IsCollapseReenactmentActive)
            {
                if(collapseReenactmentStep==0){collapseResponseMessage=lastCombatRuleMessage="GUARD — 붕괴 충격 차단";return new ReactionOutcome(ReactionType.Guard,outcome.Timing,0,0,40);}
                if(collapseReenactmentStep==1){collapseResponseMessage=lastCombatRuleMessage="EVADE — 붕괴 영역 이탈";return new ReactionOutcome(ReactionType.Dodge,outcome.Timing,0,0,0);}
                int breakDamage=Math.Min(300,Math.Max(0,bossBreak.CurrentBreak-1));
                collapseResponseMessage=lastCombatRuleMessage="PARRY — 봉인 파동 반전";return new ReactionOutcome(ReactionType.Parry,outcome.Timing,0,0,breakDamage);
            }
            if(activePattern.PatternId=="heavy_smash")
            {
                if(outcome.ResolvedReaction==ReactionType.Guard){lastCombatRuleMessage="GUARD — 파티 보호 / 팔 약점 노출";return new ReactionOutcome(outcome.ResolvedReaction,outcome.Timing,outcome.ReceivedDamage,0,40);}
                if(outcome.ResolvedReaction==ReactionType.Dodge){lastCombatRuleMessage="EVADE — 자신만 회피 / 약점 노출 없음";return new ReactionOutcome(outcome.ResolvedReaction,outcome.Timing,0,0,0);}
                lastCombatRuleMessage="PARRY — 위험한 좁은 판정 / 보상 없음";return new ReactionOutcome(outcome.ResolvedReaction,outcome.Timing,outcome.ReceivedDamage,0,10);
            }
            if(activePattern.PatternId=="ground_shockwave")
            {
                if(outcome.ResolvedReaction==ReactionType.Dodge){lastCombatRuleMessage="EVADE — 충격파 완전 회피 / 측면 약점 노출";return new ReactionOutcome(outcome.ResolvedReaction,outcome.Timing,0,0,60);}
                lastCombatRuleMessage="GUARD — 관통 피해 / 브레이크 손실 / 약점 없음";return new ReactionOutcome(outcome.ResolvedReaction,outcome.Timing,activePattern.TotalDamage/2,0,0);
            }
            if(outcome.ResolvedReaction==ReactionType.Parry){lastCombatRuleMessage="PARRY — 봉인 사슬 파괴 / 큰 브레이크·카오스";return new ReactionOutcome(outcome.ResolvedReaction,outcome.Timing,0,0,outcome.Timing==TimingResult.Perfect?240:150);}
            if(outcome.ResolvedReaction==ReactionType.Guard){lastCombatRuleMessage="GUARD — 피해 감소 / 행동 봉쇄";return new ReactionOutcome(outcome.ResolvedReaction,outcome.Timing,outcome.ReceivedDamage,0,0);}
            lastCombatRuleMessage="EVADE — 공격이 표식 동료에게 전이";return new ReactionOutcome(outcome.ResolvedReaction,outcome.Timing,activePattern.TotalDamage,0,0);
        }
        bool IsRecommendedReaction(ReactionType reaction)=>(IsCollapseReenactmentActive&&reaction==CollapseReenactmentRules.RecommendedReaction(collapseReenactmentStep))||
            (activePattern.PatternId=="heavy_smash"&&reaction==ReactionType.Guard)||
            (activePattern.PatternId=="ground_shockwave"&&reaction==ReactionType.Dodge)||(activePattern.PatternId=="seal_chain"&&reaction==ReactionType.Parry);
        static bool IsKundun(BattleUnitRuntime unit)=>unit!=null&&(unit.UnitId=="dark_wizard"||unit.UnitId=="kundun");
        static bool IsStrongSkill(SkillData skill)=>skill!=null&&(skill.CooldownTurns>0||skill.Amount>=300);
        void UnlockResonanceSkills()
        {
            var mage=Party?.Find("dark_wizard")??Party?.Find("kundun");if(mage==null)return;
            foreach(var skill in mage.Skills)if(IsStrongSkill(skill))mage.ResetCooldown(skill);
            resonanceSkillAwaitingUse=true;
        }
        void AnnounceTrauma(string message){lastCombatRuleMessage=message;notificationQueue.Enqueue(new CombatPresentationNotification(CombatNotificationType.WeaknessExposure,message,1.2f));}
        void OnTraumaChanged()
        {
            TraumaChanged?.Invoke();
        }
        bool InsideErodedWindow(float normalized,ReactionType reaction)
            =>InsideScaledWindow(normalized,reaction,trauma.TimingWindowScale);
        bool InsideScaledWindow(float normalized,ReactionType reaction,float scale)
        {
            Vector2 range;
            if(reactionTimingConfig)range=reactionTimingConfig.Range(reaction);
            else
            {
                var layout=ReactionGaugeMapping.Map(activePattern,reaction,0);
                range=new Vector2(layout.SuccessStart,layout.SuccessEnd);
            }
            float center=(range.x+range.y)*.5f;
            float half=(range.y-range.x)*.5f*scale;
            return normalized>=center-half&&normalized<=center+half;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void DebugSkipCurrentHold(){if(enableDebugCommands)phaseElapsed=999f;}
        public void DebugSetPacingFast(){if(enableDebugCommands)SetPacingMode(CombatPacingMode.Fast);}
        public void DebugSetPacingNormal(){if(enableDebugCommands)SetPacingMode(CombatPacingMode.Normal);}
        public void DebugSetPacingPresentation(){if(enableDebugCommands)SetPacingMode(CombatPacingMode.Presentation);}
        public void DebugSetNextPatternIndex(int index){if(enableDebugCommands)patternIndex=Mathf.Max(0,index);}
        public void DebugSetBossHp(int hp){if(enableDebugCommands&&Boss!=null&&hp<Boss.CurrentHp)Boss.ApplyDamage(Boss.CurrentHp-Mathf.Max(0,hp));}
        public void DebugActivateErosion(){if(enableDebugCommands)trauma.ActivateErosion();}
        public void DebugBeginBossTurn(){if(!enableDebugCommands)return;CurrentActor=Boss;CurrentActorChanged?.Invoke(Boss);BeginBossTurn();}
        public void DebugCreateWeakPoint(ReactionType reaction){if(enableDebugCommands)CreateWeakPoint(reaction);}
        public void DebugBreakBoss(){if(enableDebugCommands)ApplyBossBreak(bossBreak.CurrentBreak);}
        public void DebugTickWeakPoints(){if(enableDebugCommands)TickWeakPoints();}
        [ContextMenu("Debug/Add Chaos 25")] public void DebugAddChaos25(){if(enableDebugCommands)Chaos.AddChaos(25,ReactionType.Parry,"debug",TimingResult.Perfect);}
        [ContextMenu("Debug/Set Chaos 100")] public void DebugSetChaos100(){if(enableDebugCommands)Chaos.AddChaos(100,ReactionType.Parry,"debug",TimingResult.Perfect);}
        [ContextMenu("Debug/Reset Chaos")] public void DebugResetChaos(){if(enableDebugCommands)Chaos.Reset();}
        public void DebugSetGaugeSpeed(float value){if(enableDebugCommands)gaugeSpeedMultiplier=Mathf.Clamp(value,.5f,1.5f);}
        public bool DebugInjectOffset(float offset){if(!enableDebugCommands||Phase!=BattlePhase.ReactionTiming||reactionInputTime.HasValue)return false;
            reactionInputTime=activePattern.ImpactTime+offset;return true;}
#endif
    }
}
