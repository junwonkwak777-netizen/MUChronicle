using System;
using MUPrototype.Battle.Core;
using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    public enum TraumaPhase { FearOfTheSeal, ResonantSeal }

    // Kept temporarily for serialized source compatibility. Runtime uses the
    // standalone TraumaCombatState type so Unity does not mistake this plain
    // C# class for the ScriptableObject represented by this MonoScript.
    sealed class LegacyTraumaCombatState
    {
        public const int TimingPenaltyThreshold=60,CrisisThreshold=100;
        public event Action Changed;
        public TraumaPhase Phase{get;private set;}
        public int Value{get;private set;}
        public bool ExecutionMarkActive{get;private set;}
        public bool ProtectedMarkedAlly{get;private set;}
        public bool TeamSkillLocked=>Phase==TraumaPhase.FearOfTheSeal&&Value>=CrisisThreshold;
        public bool SupportLocked=>TeamSkillLocked;
        public bool TimingPenaltyActive=>Phase==TraumaPhase.FearOfTheSeal&&Value>=TimingPenaltyThreshold;
        public float TimingWindowScale=>TimingPenaltyActive?.8f:1f;
        public string StateName=>Phase==TraumaPhase.FearOfTheSeal?"봉인의 공포":"공명의 봉인";
        public string ResourceName=>Phase==TraumaPhase.FearOfTheSeal?"침식":"공명";
        public string SkillName=>Phase==TraumaPhase.FearOfTheSeal?"봉인 폭주":"공명 수호진";
        public void Reset(){Phase=TraumaPhase.FearOfTheSeal;Value=0;ExecutionMarkActive=false;ProtectedMarkedAlly=false;Changed?.Invoke();}
        public int AddErosion(int amount){if(amount<=0||Phase!=TraumaPhase.FearOfTheSeal)return 0;int old=Value;Value=Math.Min(CrisisThreshold,Value+amount);if(old<CrisisThreshold&&Value==CrisisThreshold)ExecutionMarkActive=true;Changed?.Invoke();return Value-old;}
        public bool ProtectMarkedAlly(){if(!ExecutionMarkActive||Phase!=TraumaPhase.FearOfTheSeal)return false;ProtectedMarkedAlly=true;Changed?.Invoke();return true;}
        public bool TryTransform(bool sealChainParried){if(Phase!=TraumaPhase.FearOfTheSeal||!ExecutionMarkActive||!ProtectedMarkedAlly||!sealChainParried)return false;Phase=TraumaPhase.ResonantSeal;ExecutionMarkActive=false;ProtectedMarkedAlly=false;Changed?.Invoke();return true;}
    }

    [CreateAssetMenu(fileName="Skill",menuName="MU Prototype/Battle/Skill")]
    public sealed class SkillDefinition : ScriptableObject
    {
        [SerializeField] string skillId, displayName;
        [SerializeField] SkillEffectType effect;
        [Min(0)][SerializeField] int amount, breakDamage, cooldownTurns;
        [SerializeField] SkillTargetType target;
        [Min(1)][SerializeField] float actionCost=1000f;
        [Header("Player Active Command")]
        [SerializeField] ActiveCommandType activeCommandType;
        [Min(.1f)][SerializeField] float timingDuration=1f;
        [Min(0)][SerializeField] float impactTime=.82f,postImpactGraceDuration=.18f;
        [SerializeField] float successWindowStart=-.25f,successWindowEnd=.1f,perfectWindowStart=-.08f,perfectWindowEnd=.04f;
        [SerializeField] float normalDamageMultiplier=1f,successDamageMultiplier=1.15f,perfectDamageMultiplier=1.3f;
        [SerializeField] float normalBreakMultiplier=1f,successBreakMultiplier=1.1f,perfectBreakMultiplier=1.25f;
        [SerializeField] PerfectBonusType perfectBonusType;
        [SerializeField] float perfectBonusValue;
        [SerializeField] string instructionText="타격 순간에 화면을 터치하세요",timingCueText="READY  ·  TAP  ·  NOW";
        [SerializeField] Sprite activeCommandIcon;
        public string SkillId=>skillId;
        public Sprite ActiveCommandIcon=>activeCommandIcon;
        public SkillActiveCommandData ToActiveCommand()=>ToData().ActiveCommand;
        public SkillData ToData()=>new SkillData(skillId,displayName,effect,amount,breakDamage,cooldownTurns,target,actionCost,
            new SkillActiveCommandData{Type=activeCommandType,TimingDuration=timingDuration,ImpactTime=impactTime,PostImpactGraceDuration=postImpactGraceDuration,
                SuccessWindowStart=successWindowStart,SuccessWindowEnd=successWindowEnd,PerfectWindowStart=perfectWindowStart,PerfectWindowEnd=perfectWindowEnd,
                NormalDamageMultiplier=normalDamageMultiplier,SuccessDamageMultiplier=successDamageMultiplier,PerfectDamageMultiplier=perfectDamageMultiplier,
                NormalBreakMultiplier=normalBreakMultiplier,SuccessBreakMultiplier=successBreakMultiplier,PerfectBreakMultiplier=perfectBreakMultiplier,
                PerfectBonusType=perfectBonusType,PerfectBonusValue=perfectBonusValue,InstructionText=instructionText,TimingCueText=timingCueText});
    }

    [CreateAssetMenu(fileName="Character",menuName="MU Prototype/Battle/Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        [SerializeField] string unitId, displayName;
        [SerializeField] BattleTeam team;
        [Min(1)][SerializeField] int maxHp=1000, attack=100, defense=100;
        [SerializeField] SkillDefinition[] skills;
        public CharacterData ToData()
        {
            var data=new SkillData[skills==null?0:skills.Length];
            for(int i=0;i<data.Length;i++) data[i]=skills[i].ToData();
            return new CharacterData(unitId,displayName,team,maxHp,attack,defense,data);
        }
    }

    [CreateAssetMenu(fileName="ChaosRewards",menuName="MU Prototype/Battle/Chaos Rewards")]
    public sealed class ChaosRewardDefinition : ScriptableObject
    {
        [Min(0)][SerializeField] int guardSuccess=5,guardPerfect=8,dodgeSuccess=10,
            dodgePerfect=15,parrySuccess=15,parryPerfect=25;
        public ChaosRewardTable ToData()=>new ChaosRewardTable(guardSuccess,guardPerfect,
            dodgeSuccess,dodgePerfect,parrySuccess,parryPerfect);
    }

    [CreateAssetMenu(fileName="TeamSkill",menuName="MU Prototype/Battle/Team Skill")]
    public sealed class TeamSkillDefinition : ScriptableObject
    {
        [SerializeField] string displayName="CHAOS UNION";
        [Min(1)][SerializeField] int chaosCost=100,damage=1000,breakDamage=300,minimumParticipants=1;
        [Min(1)][SerializeField] float actionCost=1000f;
        public TeamSkillData ToData()=>new TeamSkillData(displayName,chaosCost,damage,breakDamage,actionCost,minimumParticipants);
    }
}
