using System.Linq;
using MUPrototype.Battle.Core;
using NUnit.Framework;

namespace MUPrototype.Battle.Tests
{
    public sealed class PartyBattleCoreTests
    {
        [Test] public void PartyLivingListAndDefeat_AreCorrect()
        {
            var units=new[]{new BattleUnitRuntime(PrototypePartyData.Fairy()),new BattleUnitRuntime(PrototypePartyData.BlackKnight()),new BattleUnitRuntime(PrototypePartyData.DarkWizard())};
            var p=new BattlePartyRuntime(units);units[0].ApplyDamage(9999);
            Assert.That(p.LivingUnits.Count(),Is.EqualTo(2));Assert.That(p.IsDefeated,Is.False);
            units[1].ApplyDamage(9999);units[2].ApplyDamage(9999);Assert.That(p.IsDefeated,Is.True);
        }
        [Test] public void Chaos_StartsAtZeroAndResets()
        {
            var c=new PartyChaosGaugeRuntime();Assert.That(c.Current,Is.Zero);c.AddChaos(25,ReactionType.Parry,"f",TimingResult.Perfect);c.Reset();Assert.That(c.Current,Is.Zero);
        }
        [TestCase(ReactionType.Guard,TimingResult.Success,5)]
        [TestCase(ReactionType.Guard,TimingResult.Perfect,8)]
        [TestCase(ReactionType.Dodge,TimingResult.Success,10)]
        [TestCase(ReactionType.Dodge,TimingResult.Perfect,15)]
        [TestCase(ReactionType.Parry,TimingResult.Success,15)]
        [TestCase(ReactionType.Parry,TimingResult.Perfect,25)]
        [TestCase(ReactionType.Guard,TimingResult.Miss,0)]
        [TestCase(ReactionType.Parry,TimingResult.NoInput,0)]
        public void ChaosReward_MatchesDesign(ReactionType type,TimingResult timing,int expected)
        {Assert.That(new ChaosRewardTable().Reward(type,timing),Is.EqualTo(expected));}
        [Test] public void Chaos_ClampsAtOneHundredAndRaisesMaxOnce()
        {
            var c=new PartyChaosGaugeRuntime();int max=0;c.MaxReached+=()=>max++;
            c.AddChaos(90,ReactionType.Parry,"a",TimingResult.Perfect);c.AddChaos(25,ReactionType.Parry,"a",TimingResult.Perfect);
            c.AddChaos(25,ReactionType.Parry,"a",TimingResult.Perfect);
            Assert.That(c.Current,Is.EqualTo(100));Assert.That(c.IsFull,Is.True);Assert.That(max,Is.EqualTo(1));
        }
        [Test] public void ChaosConsume_RequiresEnoughAndConsumesOnce()
        {
            var c=new PartyChaosGaugeRuntime();Assert.That(c.Consume(100),Is.False);
            c.AddChaos(100,ReactionType.Parry,"a",TimingResult.Perfect);Assert.That(c.Consume(100),Is.True);
            Assert.That(c.Consume(100),Is.False);Assert.That(c.Current,Is.Zero);
        }
        [Test] public void TeamSkill_RequiresFullChaosAndRejectsButtonSpam()
        {
            var c=new PartyChaosGaugeRuntime();var e=new TeamSkillExecutor();var skill=new TeamSkillData();
            c.AddChaos(99,ReactionType.Parry,"a",TimingResult.Perfect);Assert.That(e.Start(c,skill,3,true),Is.False);
            c.AddChaos(1,ReactionType.Parry,"a",TimingResult.Perfect);Assert.That(e.Start(c,skill,3,true),Is.True);
            Assert.That(e.Start(c,skill,3,true),Is.False);Assert.That(c.Current,Is.Zero);
        }
        [Test] public void TeamSkillImpact_AppliesOnlyOnce()
        {
            var c=new PartyChaosGaugeRuntime();var e=new TeamSkillExecutor();c.AddChaos(100,ReactionType.Parry,"a",TimingResult.Perfect);
            e.Start(c,new TeamSkillData(),3,true);Assert.That(e.ApplyImpact(),Is.True);Assert.That(e.ApplyImpact(),Is.False);
        }
        [Test] public void DamageResult_NormalizesRemainingHp()
        {
            var result=new DamageResult{amount=250,remainingHP=750,maxHP=1000,isChaosCombo=true};
            Assert.That(result.NormalizedHP,Is.EqualTo(.75f));
            Assert.That(result.isChaosCombo,Is.True);
        }
        static SkillActiveCommandData TimingCommand()=>new SkillActiveCommandData{
            Type=ActiveCommandType.SingleTiming,TimingDuration=1,ImpactTime=.82f,
            SuccessWindowStart=-.25f,SuccessWindowEnd=.1f,PerfectWindowStart=-.08f,PerfectWindowEnd=.04f,
            NormalDamageMultiplier=1,SuccessDamageMultiplier=1.15f,PerfectDamageMultiplier=1.3f,
            NormalBreakMultiplier=1,SuccessBreakMultiplier=1.1f,PerfectBreakMultiplier=1.25f,
            PerfectBonusType=PerfectBonusType.ExtraBreakDamage,PerfectBonusValue=.25f};
        [Test] public void ActiveCommand_NoInputPreservesBaseEffect()
        {
            var c=TimingCommand();var grade=c.Judge(null);
            Assert.That(grade,Is.EqualTo(SkillTimingGrade.NoInput));Assert.That(c.DamageMultiplier(grade),Is.EqualTo(1));
            Assert.That(c.BreakMultiplier(grade),Is.EqualTo(1));
        }
        [TestCase(-.4f,SkillTimingGrade.Normal,1f,1f)]
        [TestCase(-.25f,SkillTimingGrade.Success,1.15f,1.1f)]
        [TestCase(-.08f,SkillTimingGrade.Perfect,1.3f,1.25f)]
        [TestCase(0f,SkillTimingGrade.Perfect,1.3f,1.25f)]
        [TestCase(.04f,SkillTimingGrade.Perfect,1.3f,1.25f)]
        [TestCase(.1f,SkillTimingGrade.Success,1.15f,1.1f)]
        [TestCase(.2f,SkillTimingGrade.Normal,1f,1f)]
        public void ActiveCommand_JudgesBoundariesAndMultipliers(float offset,SkillTimingGrade expected,float damage,float breaking)
        {
            var c=TimingCommand();var grade=c.Judge(offset);Assert.That(grade,Is.EqualTo(expected));
            Assert.That(c.DamageMultiplier(grade),Is.EqualTo(damage).Within(.001));Assert.That(c.BreakMultiplier(grade),Is.EqualTo(breaking).Within(.001));
        }
        [Test] public void ActiveCommand_MultipliersNeverReduceBase()
        {
            var c=TimingCommand();c.NormalDamageMultiplier=.5f;c.NormalBreakMultiplier=.2f;
            Assert.That(c.DamageMultiplier(SkillTimingGrade.Normal),Is.EqualTo(1));Assert.That(c.BreakMultiplier(SkillTimingGrade.Normal),Is.EqualTo(1));
        }
        [Test] public void ActiveCommand_ImpactZeroOffsetIsPerfectAndDefinitionValid()
        {
            var c=TimingCommand();Assert.That(c.IsValid,Is.True);Assert.That(c.Judge(0),Is.EqualTo(SkillTimingGrade.Perfect));
        }
        [Test] public void ActiveCommand_NoneDoesNotRequestTiming()
        {
            Assert.That(SkillActiveCommandData.None.Type,Is.EqualTo(ActiveCommandType.None));
        }
        [Test] public void TeamSkill_DoesNotStartAfterBossDeath()
        {
            var c=new PartyChaosGaugeRuntime();c.AddChaos(100,ReactionType.Parry,"a",TimingResult.Perfect);
            Assert.That(new TeamSkillExecutor().Start(c,new TeamSkillData(),3,false),Is.False);
        }
        [Test] public void BossTargetSelector_ReturnsOnlyLivingUnit()
        {
            var a=new BattleUnitRuntime(PrototypePartyData.Fairy());var b=new BattleUnitRuntime(PrototypePartyData.BlackKnight());
            a.ApplyDamage(a.MaxHp);var p=new BattlePartyRuntime(new[]{a,b});
            Assert.That(new BattleTargetSelector(new FixedRandom()).SelectEnemyTarget(p),Is.SameAs(b));
        }
        [Test] public void HealTarget_MustBeLivingPartyMember()
        {
            var a=new BattleUnitRuntime(PrototypePartyData.Fairy());var outsider=new BattleUnitRuntime(PrototypePartyData.BlackKnight());
            var p=new BattlePartyRuntime(new[]{a});var selector=new BattleTargetSelector(new FixedRandom());
            Assert.That(selector.IsValidHealTarget(p,a),Is.True);Assert.That(selector.IsValidHealTarget(p,outsider),Is.False);
            a.ApplyDamage(a.MaxHp);Assert.That(selector.IsValidHealTarget(p,a),Is.False);
        }
        [Test] public void PrototypeStatsAndSkills_MatchDesign()
        {
            var k=PrototypePartyData.BlackKnight();var w=PrototypePartyData.DarkWizard();var f=PrototypePartyData.Fairy();var b=PrototypePartyData.Boss();
            Assert.That(k.MaxHp,Is.EqualTo(1400));Assert.That(k.Skills.Count,Is.EqualTo(2));
            Assert.That(w.MaxHp,Is.EqualTo(900));Assert.That(f.MaxHp,Is.EqualTo(1000));Assert.That(b.MaxHp,Is.EqualTo(12000));
        }
        sealed class FixedRandom:ITargetRandom{public int Next(int count)=>0;}
    }
}
