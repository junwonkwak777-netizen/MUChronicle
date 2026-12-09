using System;
using System.Collections.Generic;
using MUPrototype.Battle.Core;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    public enum BattleUIState { Intro, PlayerTurn, EnemyTurn, ReactionWindow, ReactionResolved, BattlePaused, BattleResult }

    [Serializable] public sealed class SkillBattleUIData { public string DisplayName; public string Description; public Sprite Icon; public int RemainingTurns; public int MaxTurns; public bool IsAvailable = true; public bool IsHighlighted; }
    [Serializable] public sealed class PassiveBattleUIData { public string DisplayName; public string Description; public Sprite Icon; }
    [Serializable] public sealed class CharacterBattleUIData
    {
        public string CharacterId;
        public string DisplayName;
        public string ClassName;
        public int Level;
        public float CurrentHP;
        public float MaxHP;
        public Sprite Portrait;
        public List<SkillBattleUIData> ActiveSkills = new List<SkillBattleUIData>();
        public PassiveBattleUIData PassiveSkill;
    }
    [Serializable] public sealed class ReactionOptionUIData { public ReactionType Type; public string DisplayName; public string Description; public Sprite Icon; public bool IsAvailable = true; }
    [Serializable] public sealed class ReactionPromptUIData
    {
        public string AttackName;
        public List<string> TargetCharacterIds = new List<string>();
        public string TargetType;
        public int HitCount = 1;
        public bool GuardAvailable = true, EvadeAvailable = true, ParryAvailable = true;
        public float DurationSeconds;
        public ReactionType? RecommendedReaction;
        public string HintText;
        public string SequenceText;
        public List<ReactionOptionUIData> Options = new List<ReactionOptionUIData>();
    }
    [Serializable] public sealed class SupportBattleUIData { public string DisplayName; public Sprite Portrait; public Sprite SkillIcon; public string CooldownText; }
    [Serializable] public sealed class BossBattleUIData { public string BossId; public string DisplayName; public Sprite Portrait; public float CurrentHP; public float MaxHP; public int CurrentPhase; public bool IsDefeated; }
    public enum ReactionPointType { Arm, Side, Core }
    [Serializable] public sealed class ReactionPointUIData
    {
        public string ReactionPointId;
        public string DisplayName;
        public Transform AnchorTransform;
        public ReactionPointType PointType;
        public bool IsExposed;
        public int RemainingTurns;
        public float DamageMultiplier = 1f;
        public float BreakMultiplier = 1f;
        public bool IsTargetable;
        public bool IsSelected;
        public int CreatedOrder;
        public int StackCount = 1;
    }
}
