using System;

namespace MUPrototype.Battle.Core
{
    public readonly struct ReactionGaugeLayout
    {
        public ReactionGaugeLayout(float cursor,float impact,float successStart,float successEnd,
            float perfectStart,float perfectEnd,float input)
        {Cursor=cursor;Impact=impact;SuccessStart=successStart;SuccessEnd=successEnd;
         PerfectStart=perfectStart;PerfectEnd=perfectEnd;Input=input;}
        public float Cursor{get;} public float Impact{get;}
        public float SuccessStart{get;} public float SuccessEnd{get;}
        public float PerfectStart{get;} public float PerfectEnd{get;}
        public float Input{get;}
    }

    public static class ReactionGaugeMapping
    {
        public static ReactionGaugeLayout Map(EnemyAttackPattern pattern,ReactionType reaction,
            float currentTime,float? inputTime=null)
        {
            if(pattern==null)throw new ArgumentNullException(nameof(pattern));
            float ss,se,ps,pe;GetWindows(pattern,reaction,out ss,out se,out ps,out pe);
            float duration=Math.Max(.001f,pattern.WindupDuration);
            return new ReactionGaugeLayout(N(currentTime,duration),N(pattern.ImpactTime,duration),
                N(pattern.ImpactTime+ss,duration),N(pattern.ImpactTime+se,duration),
                N(pattern.ImpactTime+ps,duration),N(pattern.ImpactTime+pe,duration),
                inputTime.HasValue?N(inputTime.Value,duration):-1f);
        }
        public static void GetWindows(EnemyAttackPattern p,ReactionType r,
            out float successStart,out float successEnd,out float perfectStart,out float perfectEnd)
        {
            switch(r)
            {
                case ReactionType.Guard:successStart=p.GuardWindowStart;successEnd=p.GuardWindowEnd;
                    perfectStart=p.PerfectGuardWindowStart;perfectEnd=p.PerfectGuardWindowEnd;break;
                case ReactionType.Dodge:successStart=p.DodgeWindowStart;successEnd=p.DodgeWindowEnd;
                    perfectStart=p.PerfectDodgeWindowStart;perfectEnd=p.PerfectDodgeWindowEnd;break;
                case ReactionType.Parry:successStart=p.ParryWindowStart;successEnd=p.ParryWindowEnd;
                    perfectStart=p.PerfectParryWindowStart;perfectEnd=p.PerfectParryWindowEnd;break;
                default:throw new ArgumentOutOfRangeException(nameof(r));
            }
        }
        static float N(float value,float duration)=>Math.Max(0f,Math.Min(1f,value/duration));
    }

    public enum TimingGrade { Perfect,Success,TooEarly,TooLate,NoInput,NotAllowed }

    public static class ReactionTimingGradeJudge
    {
        public static TimingGrade Judge(EnemyAttackPattern pattern,ReactionType reaction,float? inputTime)
        {
            if(pattern==null)throw new ArgumentNullException(nameof(pattern));
            if(!Allowed(pattern,reaction))return TimingGrade.NotAllowed;
            if(!inputTime.HasValue)return TimingGrade.NoInput;
            float ss,se,ps,pe;ReactionGaugeMapping.GetWindows(pattern,reaction,out ss,out se,out ps,out pe);
            float offset=inputTime.Value-pattern.ImpactTime;
            if(Inside(offset,ps,pe))return TimingGrade.Perfect;
            if(Inside(offset,ss,se))return TimingGrade.Success;
            return offset<ss?TimingGrade.TooEarly:TimingGrade.TooLate;
        }
        static bool Allowed(EnemyAttackPattern p,ReactionType r)
        {
            PlayerReactionOptions o=r==ReactionType.Guard?PlayerReactionOptions.Guard:
                r==ReactionType.Dodge?PlayerReactionOptions.Dodge:PlayerReactionOptions.Parry;
            return (p.AllowedReactions&o)!=0;
        }
        static bool Inside(float v,float a,float b)=>v>=a-.000001f&&v<=b+.000001f;
    }

    public readonly struct ReactionResultViewData
    {
        public ReactionResultViewData(string title,string reason,bool success)
        {Title=title;Reason=reason;IsSuccess=success;}
        public string Title{get;} public string Reason{get;} public bool IsSuccess{get;}
    }
    public static class ReactionResultFormatter
    {
        public static ReactionResultViewData Format(ReactionType selected,TimingGrade grade)
        {
            string reaction=selected==ReactionType.Guard?"가드":selected==ReactionType.Dodge?"회피":"패링";
            switch(grade)
            {
                case TimingGrade.Perfect:return new ReactionResultViewData(selected==ReactionType.Parry?"퍼펙트 패링":"완벽 "+reaction,"",true);
                case TimingGrade.Success:return new ReactionResultViewData(reaction+" 성공","",true);
                case TimingGrade.TooEarly:return new ReactionResultViewData(reaction+" 실패","너무 빠름",false);
                case TimingGrade.TooLate:return new ReactionResultViewData(reaction+" 실패","너무 늦음",false);
                case TimingGrade.NoInput:return new ReactionResultViewData("자동 방어","입력 시간 초과",false);
                default:return new ReactionResultViewData(reaction+" 불가","선택할 수 없음",false);
            }
        }
    }
}
