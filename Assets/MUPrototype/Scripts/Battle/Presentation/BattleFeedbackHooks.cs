using System;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Runtime;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    [RequireComponent(typeof(PartyBattleController),typeof(AudioSource))]
    public sealed class BattleFeedbackHooks : MonoBehaviour
    {
        [Header("Battle music")]
        [SerializeField] AudioClip battleBgm;
        [SerializeField,Range(0f,1f)] float bgmVolume=.55f;
        [Header("Character skill SFX")]
        [SerializeField] AudioClip knightSkill,wizardSkill,fairySkill,bossSkill,reactionSfx;
        [SerializeField] AudioClip chaosSkill;
        [SerializeField,Range(0f,1f)] float sfxVolume=1f;
        [SerializeField] AudioClip skillStart,skillImpact,bossTelegraph,bossImpact,guardSuccess,evadeSuccess,parrySuccess,perfectParry,reactionFail,weakPointExposed,bossBreak,bossDeath;
        PartyBattleController battle;AudioSource source,bgmSource;
        public event Action OnSkillImpact,OnGuardImpact,OnEvadeSuccess,OnParryImpact,OnPerfectParry,OnCharacterHit,OnBossHit,OnBossBreak,OnBossDeath,OnWeakPointExposed;
        void Awake()
        {
            battle=GetComponent<PartyBattleController>();source=GetComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=0;source.volume=sfxVolume;
            bgmSource=gameObject.AddComponent<AudioSource>();bgmSource.playOnAwake=false;bgmSource.loop=true;bgmSource.spatialBlend=0;bgmSource.volume=bgmVolume;bgmSource.clip=battleBgm;
        }
        void OnEnable()
        {
            battle.PhaseChanged+=PhaseChanged;battle.ReactionResolved+=ReactionResolved;battle.PresentationCue+=Cue;battle.WeakPointExposed+=WeakPoint;
            battle.PlayerSkillTimingResolved+=PlayerSkillResolved;
            battle.TeamSkillStarted+=TeamSkillStarted;
            battle.ReactionTimingSubmitted+=ReactionTimingSubmitted;
            battle.TraumaCutsceneRequested+=PauseBgm;battle.TraumaCutsceneCompleted+=ResumeBgm;
            if(battleBgm&&!bgmSource.isPlaying)bgmSource.Play();
        }
        void OnDisable()
        {
            if(!battle)return;battle.PhaseChanged-=PhaseChanged;battle.ReactionResolved-=ReactionResolved;battle.PresentationCue-=Cue;battle.WeakPointExposed-=WeakPoint;
            battle.PlayerSkillTimingResolved-=PlayerSkillResolved;
            battle.TeamSkillStarted-=TeamSkillStarted;
            battle.ReactionTimingSubmitted-=ReactionTimingSubmitted;
            battle.TraumaCutsceneRequested-=PauseBgm;battle.TraumaCutsceneCompleted-=ResumeBgm;if(bgmSource)bgmSource.Stop();
        }
        void PhaseChanged(BattlePhase previous,BattlePhase next)
        {
            if(next==BattlePhase.PlayerActionImpact){Play(skillImpact);OnSkillImpact?.Invoke();OnBossHit?.Invoke();}
            else if(next==BattlePhase.EnemyAttackAnnouncement)Play(bossTelegraph);
            else if(next==BattlePhase.EnemyImpact)Play(bossImpact);
            else if(next==BattlePhase.Stagger){Play(bossBreak);OnBossBreak?.Invoke();}
            else if(next==BattlePhase.Victory){Play(bossDeath);OnBossDeath?.Invoke();}
        }
        void ReactionResolved(ReactionOutcome result)
        {
            bool success=result.Timing==TimingResult.Success||result.Timing==TimingResult.Perfect;
            if(!success){Play(reactionFail?reactionFail:reactionSfx);OnCharacterHit?.Invoke();return;}
            if(result.ResolvedReaction==ReactionType.Guard){Play(guardSuccess?guardSuccess:reactionSfx);OnGuardImpact?.Invoke();}
            else if(result.ResolvedReaction==ReactionType.Dodge){Play(evadeSuccess?evadeSuccess:reactionSfx);OnEvadeSuccess?.Invoke();}
            else {var specific=result.Timing==TimingResult.Perfect?perfectParry:parrySuccess;Play(specific?specific:reactionSfx);OnParryImpact?.Invoke();if(result.Timing==TimingResult.Perfect)OnPerfectParry?.Invoke();}
        }
        void Cue(ReactionPresentationCue cue){if(cue==ReactionPresentationCue.AttackImpact)Play(bossImpact);}
        void WeakPoint(ActiveWeakPointExposure point){Play(weakPointExposed);OnWeakPointExposed?.Invoke();}
        void PlayerSkillResolved(SkillActiveCommandResult result){Play(SkillClipFor(result.ActorId)??skillStart);}
        void TeamSkillStarted()
        {
            if(chaosSkill){Play(chaosSkill);return;}
            // Until a dedicated mix is assigned, layer the three participant skill
            // clips so the Chaos Union is never silent and remains distinct.
            Play(knightSkill);Play(wizardSkill);Play(fairySkill);
        }
        void ReactionTimingSubmitted(ReactionType reaction,float normalized,TimingResult timing){Play(bossSkill);}
        void PauseBgm(){if(bgmSource&&bgmSource.isPlaying)bgmSource.Pause();}
        void ResumeBgm(){if(bgmSource&&battleBgm)bgmSource.UnPause();}
        AudioClip SkillClipFor(string actorId)=>actorId=="black_knight"?knightSkill:actorId=="dark_wizard"?wizardSkill:actorId=="fairy"?fairySkill:null;
        void Play(AudioClip clip){if(clip&&source)source.PlayOneShot(clip);}
    }
}
