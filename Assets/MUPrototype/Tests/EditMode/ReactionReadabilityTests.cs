using MUPrototype.Battle.Core;
using NUnit.Framework;

namespace MUPrototype.Battle.Tests
{
    public sealed class ReactionReadabilityTests
    {
        static EnemyAttackPattern Pattern(PlayerReactionOptions allowed=
            PlayerReactionOptions.Guard|PlayerReactionOptions.Dodge|PlayerReactionOptions.Parry)=>
            new EnemyAttackPattern("test","Test",240,1.2f,1.3f,1.2f,.5f,.5f,.9f,1.1f,1,allowed,0,
                -.7f,.1f,60,-.15f,.05f,80,-.3f,.1f,-.1f,.05f,-.15f,.07f,50,-.06f,.03f,100,100);
        [Test] public void Mapping_ImpactUsesPatternTimeline()
        {Assert.That(ReactionGaugeMapping.Map(Pattern(),ReactionType.Parry,0).Impact,Is.EqualTo(1.2f/1.3f).Within(.0001));}
        [Test] public void Mapping_WindowsUseImpactRelativeTimes()
        {var m=ReactionGaugeMapping.Map(Pattern(),ReactionType.Parry,0);Assert.That(m.SuccessStart,Is.EqualTo(1.05f/1.3f).Within(.0001));Assert.That(m.SuccessEnd,Is.EqualTo(1.27f/1.3f).Within(.0001));}
        [Test] public void PerfectWindow_IsInsideSuccess()
        {foreach(ReactionType r in new[]{ReactionType.Guard,ReactionType.Dodge,ReactionType.Parry}){var m=ReactionGaugeMapping.Map(Pattern(),r,0);Assert.That(m.PerfectStart,Is.GreaterThanOrEqualTo(m.SuccessStart));Assert.That(m.PerfectEnd,Is.LessThanOrEqualTo(m.SuccessEnd));}}
        [Test] public void DifficultyWidths_AreGuardThenDodgeThenParry()
        {var g=ReactionGaugeMapping.Map(Pattern(),ReactionType.Guard,0);var d=ReactionGaugeMapping.Map(Pattern(),ReactionType.Dodge,0);var p=ReactionGaugeMapping.Map(Pattern(),ReactionType.Parry,0);
            Assert.That(g.SuccessEnd-g.SuccessStart,Is.GreaterThan(d.SuccessEnd-d.SuccessStart));Assert.That(d.SuccessEnd-d.SuccessStart,Is.GreaterThan(p.SuccessEnd-p.SuccessStart));}
        [Test] public void CursorAndInput_MapFromSameTimeline()
        {var m=ReactionGaugeMapping.Map(Pattern(),ReactionType.Guard,.65f,.39f);Assert.That(m.Cursor,Is.EqualTo(.5f).Within(.0001));Assert.That(m.Input,Is.EqualTo(.3f).Within(.0001));}
        [Test] public void PostImpactLateArea_IsVisible()
        {var m=ReactionGaugeMapping.Map(Pattern(),ReactionType.Parry,0);Assert.That(m.Impact,Is.LessThan(1));Assert.That(m.SuccessEnd,Is.GreaterThan(m.Impact));}

        [TestCase(ReactionType.Guard,-.15f,TimingGrade.Perfect)]
        [TestCase(ReactionType.Guard,.05f,TimingGrade.Perfect)]
        [TestCase(ReactionType.Guard,-.70f,TimingGrade.Success)]
        [TestCase(ReactionType.Guard,.10f,TimingGrade.Success)]
        [TestCase(ReactionType.Guard,-.71f,TimingGrade.TooEarly)]
        [TestCase(ReactionType.Guard,.11f,TimingGrade.TooLate)]
        [TestCase(ReactionType.Dodge,-.10f,TimingGrade.Perfect)]
        [TestCase(ReactionType.Dodge,.05f,TimingGrade.Perfect)]
        [TestCase(ReactionType.Dodge,-.30f,TimingGrade.Success)]
        [TestCase(ReactionType.Dodge,.10f,TimingGrade.Success)]
        [TestCase(ReactionType.Dodge,-.31f,TimingGrade.TooEarly)]
        [TestCase(ReactionType.Dodge,.11f,TimingGrade.TooLate)]
        [TestCase(ReactionType.Parry,-.06f,TimingGrade.Perfect)]
        [TestCase(ReactionType.Parry,.03f,TimingGrade.Perfect)]
        [TestCase(ReactionType.Parry,-.15f,TimingGrade.Success)]
        [TestCase(ReactionType.Parry,.07f,TimingGrade.Success)]
        [TestCase(ReactionType.Parry,-.16f,TimingGrade.TooEarly)]
        [TestCase(ReactionType.Parry,.08f,TimingGrade.TooLate)]
        public void TimingGrade_Boundaries(ReactionType reaction,float offset,TimingGrade expected)
        {Assert.That(ReactionTimingGradeJudge.Judge(Pattern(),reaction,1.2f+offset),Is.EqualTo(expected));}
        [Test] public void TimingGrade_NoInput()
        {Assert.That(ReactionTimingGradeJudge.Judge(Pattern(),ReactionType.Parry,null),Is.EqualTo(TimingGrade.NoInput));}
        [Test] public void TimingGrade_NotAllowed()
        {Assert.That(ReactionTimingGradeJudge.Judge(Pattern(PlayerReactionOptions.Guard),ReactionType.Parry,1.2f),Is.EqualTo(TimingGrade.NotAllowed));}
        [TestCase(ReactionType.Parry,TimingGrade.TooEarly,"패링 실패","너무 빠름")]
        [TestCase(ReactionType.Dodge,TimingGrade.TooLate,"회피 실패","너무 늦음")]
        [TestCase(ReactionType.Guard,TimingGrade.Perfect,"완벽 가드","")]
        public void ResultFormatter_UsesActualGrade(ReactionType type,TimingGrade grade,string title,string reason)
        {var v=ReactionResultFormatter.Format(type,grade);Assert.That(v.Title,Is.EqualTo(title));Assert.That(v.Reason,Is.EqualTo(reason));}
        [Test] public void PerfectParry_ProducesZeroDamageBreakAndCounter()
        {var r=EnemyReactionResolver.Resolve(Pattern(),ReactionType.Parry,1.2f);Assert.That(r.ReceivedDamage,Is.Zero);Assert.That(r.BreakDamage,Is.EqualTo(100));Assert.That(r.CounterDamage,Is.EqualTo(100));}
        [Test] public void FailedReaction_HasNoChaosReward()
        {Assert.That(new ChaosRewardTable().Reward(ReactionType.Parry,TimingResult.Miss),Is.Zero);}
    }
}
