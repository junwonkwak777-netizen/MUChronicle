using System.Collections.Generic;
using System.Linq;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Runtime;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    [RequireComponent(typeof(PartyBattleController))]
    public sealed class BattlePlaytestTelemetry : MonoBehaviour
    {
        PartyBattleController battle;float startedAt;readonly Dictionary<string,int[]> skills=new Dictionary<string,int[]>();int guard,guardSuccess,evade,evadeSuccess,parry,parrySuccess,perfect,fail,weakPoints,chaos;
        void Awake(){battle=GetComponent<PartyBattleController>();}
        void OnEnable(){battle.PhaseChanged+=Phase;battle.SkillUsed+=Skill;battle.ReactionResolved+=Reaction;battle.WeakPointExposed+=WeakPoint;}
        void OnDisable(){if(!battle)return;battle.PhaseChanged-=Phase;battle.SkillUsed-=Skill;battle.ReactionResolved-=Reaction;battle.WeakPointExposed-=WeakPoint;}
        void Phase(BattlePhase previous,BattlePhase next)
        {
            if(next==BattlePhase.Initializing)ResetStats();
            if(next==BattlePhase.Victory||next==BattlePhase.Defeat)Debug.Log($"[BattleSummary] result={next}, duration={Time.unscaledTime-startedAt:0.0}s, auto={battle.IsAutoBattle}, skills={string.Join(";",skills.Select(x=>$"{x.Key}:{x.Value[0]}/{x.Value[1]}"))}, guard={guard}/{guardSuccess}, evade={evade}/{evadeSuccess}, parry={parry}/{parrySuccess}, perfect={perfect}, fail={fail}, weakPoints={weakPoints}, chaosGain={chaos}, partyHP={string.Join("/",battle.Party.Units.Select(x=>x.CurrentHp))}");
        }
        void Skill(string id,int index){if(!skills.TryGetValue(id,out var values))skills[id]=values=new int[2];if(index>=0&&index<2)values[index]++;}
        void Reaction(ReactionOutcome result)
        {
            bool success=result.Timing==TimingResult.Success||result.Timing==TimingResult.Perfect;if(result.ResolvedReaction==ReactionType.Guard){guard++;if(success)guardSuccess++;}else if(result.ResolvedReaction==ReactionType.Dodge){evade++;if(success)evadeSuccess++;}else{parry++;if(success)parrySuccess++;}if(result.Timing==TimingResult.Perfect)perfect++;if(!success)fail++;chaos+=battle.LastChaosEarned;
        }
        void WeakPoint(ActiveWeakPointExposure point){weakPoints++;}
        void ResetStats(){startedAt=Time.unscaledTime;skills.Clear();guard=guardSuccess=evade=evadeSuccess=parry=parrySuccess=perfect=fail=weakPoints=chaos=0;}
    }
}
