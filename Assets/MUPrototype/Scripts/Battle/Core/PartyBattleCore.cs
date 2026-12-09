using System;
using System.Collections.Generic;
using System.Linq;

namespace MUPrototype.Battle.Core
{
    public enum BattleTeam { Player, Enemy }
    public enum SkillEffectType { Damage, Heal }
    public enum SkillTargetType { Boss, SingleAlly, Single, AllParty }

    public sealed class SkillData
    {
        public SkillData(string id, string name, SkillEffectType effect, int amount,
            int breakDamage, int cooldown, SkillTargetType target, float actionCost = 1000f,
            SkillActiveCommandData activeCommand = null)
        {
            Id = id; DisplayName = name; Effect = effect; Amount = amount;
            BreakDamage = breakDamage; CooldownTurns = cooldown; Target = target;
            ActionCost = actionCost;
            ActiveCommand = activeCommand ?? SkillActiveCommandData.None;
        }
        public string Id { get; }
        public string DisplayName { get; }
        public SkillEffectType Effect { get; }
        public int Amount { get; }
        public int BreakDamage { get; }
        public int CooldownTurns { get; }
        public SkillTargetType Target { get; }
        public float ActionCost { get; }
        public SkillActiveCommandData ActiveCommand { get; }
    }

    public sealed class CharacterData
    {
        public CharacterData(string id, string name, BattleTeam team, int hp,
            int attack, int defense, IEnumerable<SkillData> skills)
        {
            if (string.IsNullOrEmpty(id)) throw new ArgumentException(nameof(id));
            UnitId = id; DisplayName = name; Team = team; MaxHp = hp;
            Attack = attack; Defense = defense;
            Skills = (skills ?? Enumerable.Empty<SkillData>()).ToArray();
        }
        public string UnitId { get; }
        public string DisplayName { get; }
        public BattleTeam Team { get; }
        public int MaxHp { get; }
        public int Attack { get; }
        public int Defense { get; }
        public IReadOnlyList<SkillData> Skills { get; }
    }

    public sealed class BattleUnitRuntime
    {
        private readonly Dictionary<string, int> cooldowns = new Dictionary<string, int>();
        public BattleUnitRuntime(CharacterData definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            CurrentHp = definition.MaxHp;
            foreach (var skill in definition.Skills) cooldowns[skill.Id] = 0;
        }
        public event Action<BattleUnitRuntime, int, int> HpChanged;
        public event Action<BattleUnitRuntime> KnockedOut;
        public CharacterData Definition { get; }
        public string UnitId => Definition.UnitId;
        public string DisplayName => Definition.DisplayName;
        public BattleTeam Team => Definition.Team;
        public int MaxHp => Definition.MaxHp;
        public int CurrentHp { get; private set; }
        public int Attack => Definition.Attack;
        public int Defense => Definition.Defense;
        public bool IsAlive => CurrentHp > 0;
        public bool IsStaggered { get; private set; }
        public IReadOnlyList<SkillData> Skills => Definition.Skills;

        public void ApplyDamage(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            int old = CurrentHp;
            CurrentHp = Math.Max(0, CurrentHp - amount);
            if (old != CurrentHp) HpChanged?.Invoke(this, old, CurrentHp);
            if (old > 0 && CurrentHp == 0) KnockedOut?.Invoke(this);
        }
        public bool Heal(int amount)
        {
            if (!IsAlive || amount <= 0) return false;
            int old = CurrentHp;
            CurrentHp = Math.Min(MaxHp, CurrentHp + amount);
            if (old != CurrentHp) HpChanged?.Invoke(this, old, CurrentHp);
            return old != CurrentHp;
        }
        public bool CanUse(SkillData skill) =>
            IsAlive && skill != null && GetCooldown(skill.Id) == 0;
        public int GetCooldown(string skillId) =>
            cooldowns.TryGetValue(skillId, out int value) ? value : 0;
        public void StartCooldown(SkillData skill)
        {
            if (skill != null) cooldowns[skill.Id] = skill.CooldownTurns;
        }
        public void ResetCooldown(SkillData skill)
        {
            if (skill != null && cooldowns.ContainsKey(skill.Id)) cooldowns[skill.Id] = 0;
        }
        public void TickCooldowns()
        {
            foreach (var key in cooldowns.Keys.ToArray())
                cooldowns[key] = Math.Max(0, cooldowns[key] - 1);
        }
        public void SetStaggered(bool value) => IsStaggered = value;
    }

    public sealed class BattlePartyRuntime
    {
        private readonly List<BattleUnitRuntime> units;
        public BattlePartyRuntime(IEnumerable<BattleUnitRuntime> units)
        {
            this.units = new List<BattleUnitRuntime>(units ?? throw new ArgumentNullException(nameof(units)));
        }
        public IReadOnlyList<BattleUnitRuntime> Units => units;
        public IEnumerable<BattleUnitRuntime> LivingUnits => units.Where(x => x.IsAlive);
        public bool IsDefeated => !LivingUnits.Any();
        public BattleUnitRuntime Find(string id) => units.FirstOrDefault(x => x.UnitId == id);
    }

    public struct ChaosChange
    {
        public ChaosChange(int previous, int added, int current, ReactionType reaction,
            string sourceUnit, TimingResult timing)
        { PreviousValue=previous; AddedValue=added; CurrentValue=current;
          SourceReaction=reaction; SourceUnit=sourceUnit; Timing=timing; }
        public int PreviousValue { get; }
        public int AddedValue { get; }
        public int CurrentValue { get; }
        public bool IsFull => CurrentValue >= 100;
        public ReactionType SourceReaction { get; }
        public string SourceUnit { get; }
        public TimingResult Timing { get; }
    }

    public sealed class PartyChaosGaugeRuntime
    {
        public const int Maximum = 100;
        public event Action<ChaosChange> Changed;
        public event Action MaxReached;
        public int Current { get; private set; }
        public int Max => Maximum;
        public bool IsFull => Current >= Maximum;
        public int AddChaos(int amount, ReactionType reaction, string sourceUnit, TimingResult timing)
        {
            if (amount <= 0 || IsFull) return 0;
            int old = Current; Current = Math.Min(Maximum, Current + amount);
            int added = Current - old;
            Changed?.Invoke(new ChaosChange(old, added, Current, reaction, sourceUnit, timing));
            if (old < Maximum && IsFull) MaxReached?.Invoke();
            return added;
        }
        public bool Consume(int amount)
        {
            if (amount <= 0 || Current < amount) return false;
            int old = Current; Current -= amount;
            Changed?.Invoke(new ChaosChange(old, -amount, Current, ReactionType.Guard, "", TimingResult.Miss));
            return true;
        }
        public void Reset()
        {
            int old = Current; Current = 0;
            if (old != 0) Changed?.Invoke(new ChaosChange(old, -old, 0, ReactionType.Guard, "", TimingResult.Miss));
        }
    }

    public sealed class ChaosRewardTable
    {
        public ChaosRewardTable(int gs=5,int gp=8,int ds=10,int dp=15,int ps=15,int pp=25)
        { GuardSuccess=gs; GuardPerfect=gp; DodgeSuccess=ds; DodgePerfect=dp; ParrySuccess=ps; ParryPerfect=pp; }
        public int GuardSuccess { get; } public int GuardPerfect { get; }
        public int DodgeSuccess { get; } public int DodgePerfect { get; }
        public int ParrySuccess { get; } public int ParryPerfect { get; }
        public int Reward(ReactionType type, TimingResult timing)
        {
            if (timing != TimingResult.Success && timing != TimingResult.Perfect) return 0;
            if(type==ReactionType.Guard) return timing==TimingResult.Perfect?GuardPerfect:GuardSuccess;
            if(type==ReactionType.Dodge) return timing==TimingResult.Perfect?DodgePerfect:DodgeSuccess;
            return timing==TimingResult.Perfect?ParryPerfect:ParrySuccess;
        }
    }

    public interface ITargetRandom { int Next(int count); }
    public sealed class SeededTargetRandom : ITargetRandom
    {
        private readonly Random random;
        public SeededTargetRandom(int seed) { random = new Random(seed); }
        public int Next(int count) => random.Next(count);
    }
    public sealed class BattleTargetSelector
    {
        private readonly ITargetRandom random;
        public BattleTargetSelector(ITargetRandom random) { this.random=random; }
        public BattleUnitRuntime SelectEnemyTarget(BattlePartyRuntime party)
        {
            var living=party.LivingUnits.ToArray();
            return living.Length==0?null:living[random.Next(living.Length)];
        }
        public bool IsValidHealTarget(BattlePartyRuntime party, BattleUnitRuntime target) =>
            target != null && target.IsAlive && party.Units.Contains(target);
    }

    public sealed class TeamSkillData
    {
        public TeamSkillData(string name="CHAOS UNION",int cost=100,int damage=1000,
            int breakDamage=300,float actionCost=1000f,int minimumParticipants=1)
        { DisplayName=name; ChaosCost=cost; Damage=damage; BreakDamage=breakDamage;
          ActionCost=actionCost; MinimumParticipants=minimumParticipants; }
        public string DisplayName{get;} public int ChaosCost{get;} public int Damage{get;}
        public int BreakDamage{get;} public float ActionCost{get;} public int MinimumParticipants{get;}
    }

    public sealed class TeamSkillExecutor
    {
        private bool running, impactApplied;
        public int SessionId { get; private set; }
        public bool CanStart(PartyChaosGaugeRuntime chaos, int participants, bool bossAlive) =>
            !running && bossAlive && chaos.IsFull && participants > 0;
        public bool Start(PartyChaosGaugeRuntime chaos, TeamSkillData skill, int participants, bool bossAlive)
        {
            if(!CanStart(chaos,participants,bossAlive) || !chaos.Consume(skill.ChaosCost)) return false;
            running=true; impactApplied=false; SessionId++; return true;
        }
        public bool ApplyImpact()
        {
            if(!running || impactApplied) return false; impactApplied=true; return true;
        }
        public void Complete() { running=false; }
        public void Reset() { running=false; impactApplied=false; }
    }

    public static class PrototypePartyData
    {
        public static CharacterData BlackKnight() => new CharacterData("black_knight","Black Knight",BattleTeam.Player,1400,150,120,new[]{
            new SkillData("smash","Black Knight Smash",SkillEffectType.Damage,250,100,0,SkillTargetType.Boss),
            new SkillData("shield_strike","Shield Strike",SkillEffectType.Damage,160,160,2,SkillTargetType.Boss)});
        public static CharacterData DarkWizard() => new CharacterData("dark_wizard","Dark Wizard",BattleTeam.Player,900,190,70,new[]{
            new SkillData("meteor","Meteor",SkillEffectType.Damage,320,50,2,SkillTargetType.Boss),
            new SkillData("lightning","Lightning",SkillEffectType.Damage,220,90,0,SkillTargetType.Boss)});
        public static CharacterData Fairy() => new CharacterData("fairy","Fairy",BattleTeam.Player,1000,130,80,new[]{
            new SkillData("piercing_arrow","Piercing Arrow",SkillEffectType.Damage,210,70,0,SkillTargetType.Boss),
            new SkillData("heal","Heal",SkillEffectType.Heal,250,0,2,SkillTargetType.SingleAlly)});
        public static CharacterData Boss(int hp=12000) => new CharacterData("boss","Boss",BattleTeam.Enemy,hp,150,100,Array.Empty<SkillData>());
    }
}
