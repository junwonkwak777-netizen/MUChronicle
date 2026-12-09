using System;

namespace MUPrototype.Battle.Core
{
    public enum ActiveCommandType { None, SingleTiming, MultiTiming, HoldRelease }
    public enum SkillTimingGrade { Normal, Success, Perfect, NoInput }
    public enum PerfectBonusType { None, ExtraDamage, ExtraBreakDamage, ExtraHit, CooldownReduction, BonusHeal, Shield }

    [Serializable]
    public sealed class SkillActiveCommandData
    {
        public ActiveCommandType Type;
        public float TimingDuration, ImpactTime, PostImpactGraceDuration;
        public float SuccessWindowStart, SuccessWindowEnd, PerfectWindowStart, PerfectWindowEnd;
        public float NormalDamageMultiplier, SuccessDamageMultiplier, PerfectDamageMultiplier;
        public float NormalBreakMultiplier, SuccessBreakMultiplier, PerfectBreakMultiplier;
        public PerfectBonusType PerfectBonusType;
        public float PerfectBonusValue;
        public string InstructionText, TimingCueText;

        public static SkillActiveCommandData None => new SkillActiveCommandData {
            Type=ActiveCommandType.None,NormalDamageMultiplier=1,SuccessDamageMultiplier=1.15f,PerfectDamageMultiplier=1.3f,
            NormalBreakMultiplier=1,SuccessBreakMultiplier=1.1f,PerfectBreakMultiplier=1.25f };
        public bool IsValid => Type==ActiveCommandType.None ||
            TimingDuration>0&&ImpactTime>=0&&ImpactTime<=TimingDuration&&PerfectWindowStart<=0&&PerfectWindowEnd>=0;
        public SkillTimingGrade Judge(float? offset)
        {
            if(!offset.HasValue)return SkillTimingGrade.NoInput;
            float value=offset.Value;
            if(value>=PerfectWindowStart&&value<=PerfectWindowEnd)return SkillTimingGrade.Perfect;
            if(value>=SuccessWindowStart&&value<=SuccessWindowEnd)return SkillTimingGrade.Success;
            return SkillTimingGrade.Normal;
        }
        public SkillActiveCommandData WithScaledWindows(float scale)
        {
            scale=Math.Max(0f,Math.Min(1f,scale));
            float successCenter=(SuccessWindowStart+SuccessWindowEnd)*.5f;
            float successHalf=(SuccessWindowEnd-SuccessWindowStart)*.5f*scale;
            float perfectCenter=(PerfectWindowStart+PerfectWindowEnd)*.5f;
            float perfectHalf=(PerfectWindowEnd-PerfectWindowStart)*.5f*scale;
            return new SkillActiveCommandData {
                Type=Type,TimingDuration=TimingDuration,ImpactTime=ImpactTime,PostImpactGraceDuration=PostImpactGraceDuration,
                SuccessWindowStart=successCenter-successHalf,SuccessWindowEnd=successCenter+successHalf,
                PerfectWindowStart=perfectCenter-perfectHalf,PerfectWindowEnd=perfectCenter+perfectHalf,
                NormalDamageMultiplier=NormalDamageMultiplier,SuccessDamageMultiplier=SuccessDamageMultiplier,PerfectDamageMultiplier=PerfectDamageMultiplier,
                NormalBreakMultiplier=NormalBreakMultiplier,SuccessBreakMultiplier=SuccessBreakMultiplier,PerfectBreakMultiplier=PerfectBreakMultiplier,
                PerfectBonusType=PerfectBonusType,PerfectBonusValue=PerfectBonusValue,
                InstructionText=InstructionText,TimingCueText=TimingCueText
            };
        }
        public float DamageMultiplier(SkillTimingGrade grade)=>Math.Max(1f,grade==SkillTimingGrade.Perfect?PerfectDamageMultiplier:grade==SkillTimingGrade.Success?SuccessDamageMultiplier:NormalDamageMultiplier);
        public float BreakMultiplier(SkillTimingGrade grade)=>Math.Max(1f,grade==SkillTimingGrade.Perfect?PerfectBreakMultiplier:grade==SkillTimingGrade.Success?SuccessBreakMultiplier:NormalBreakMultiplier);
    }

    public struct SkillActiveCommandResult
    {
        public string SkillId,ActorId;
        public SkillTimingGrade TimingGrade;
        public float InputOffset,DamageMultiplier,BreakMultiplier;
        public PerfectBonusType PerfectBonusType;
        public float PerfectBonusValue;
        public bool InputRecorded;
        public int SessionId;
    }
}
