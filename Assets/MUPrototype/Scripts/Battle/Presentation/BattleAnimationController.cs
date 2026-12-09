using System;
using System.Collections;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    public enum BattleAnimationType { Idle,Skill01,Skill02,Guard,Evade,Parry,Hit,Death,Victory,BossAttack01,BossAttack02,BossBreak }
    public enum BattleActionAnimationState { None,Starting,Playing,Impact,Recovering,Completed }

    public sealed class BattleAnimationController : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] float crossFadeDuration=.1f;
        [SerializeField] float skill01ImpactNormalizedTime=.45f,skill02ImpactNormalizedTime=.52f;
        [SerializeField] bool guardFallback=true,evadeFallback=true,parryFallback=true,victoryFallback=true;
        Coroutine fallbackRoutine,impactRoutine;Vector3 origin;Quaternion originRotation;int idleStateHash;bool maintainIdle;float idleCheckAt;
        Transform upperArmL,upperArmR,lowerArmL,lowerArmR;Quaternion upperArmLOrigin,upperArmROrigin,lowerArmLOrigin,lowerArmROrigin;bool proceduralFallback;
        public event Action Impact,ActionFinished;
        public BattleActionAnimationState State{get;private set;}
        public Animator Animator=>animator;
        public string CurrentClipName
        {
            get
            {
                if(!animator||!animator.isActiveAndEnabled||animator.layerCount==0)return string.Empty;
                var clips=animator.GetCurrentAnimatorClipInfo(0);
                return clips.Length>0&&clips[0].clip?clips[0].clip.name:string.Empty;
            }
        }
        void Awake()
        {
            if(!animator)animator=GetComponent<Animator>()??GetComponentInChildren<Animator>();origin=transform.position;originRotation=transform.rotation;
            proceduralFallback=!animator||!animator.runtimeAnimatorController;FindFallbackBones(transform);
            if(proceduralFallback&&animator)animator.enabled=false;ApplyCombatPose();
        }
        void OnEnable(){if(animator&&animator.runtimeAnimatorController)PlayIdle();}
        void Update()
        {
            if(!maintainIdle||proceduralFallback||!animator||!animator.isActiveAndEnabled||Time.unscaledTime<idleCheckAt)return;
            idleCheckAt=Time.unscaledTime+.2f;
            var clips=animator.GetCurrentAnimatorClipInfo(0);
            bool idle=clips.Length>0;
            for(int i=0;i<clips.Length;i++)if(!clips[i].clip||clips[i].clip.name.IndexOf("idle",StringComparison.OrdinalIgnoreCase)<0){idle=false;break;}
            if(idle)return;
            ConfigureIdleParameters();
            if(idleStateHash!=0)animator.CrossFade(idleStateHash,crossFadeDuration,0);
        }
        public void PlayIdle()=>ReturnToIdle();
        public void ReturnToIdle()
        {
            if(fallbackRoutine!=null)StopCoroutine(fallbackRoutine);
            if(impactRoutine!=null)StopCoroutine(impactRoutine);
            fallbackRoutine=impactRoutine=null;transform.position=origin;transform.rotation=originRotation;
            maintainIdle=true;
            if(proceduralFallback){State=BattleActionAnimationState.None;ApplyCombatPose();return;}
            if(!animator||!animator.runtimeAnimatorController)return;
            animator.enabled=true;animator.speed=1;ConfigureIdleParameters();int hash=ResolveStateHash(BattleAnimationType.Idle);idleStateHash=hash;
            if(hash!=0){State=BattleActionAnimationState.None;animator.CrossFade(hash,crossFadeDuration,0);}
            else{animator.Rebind();animator.Update(0);State=BattleActionAnimationState.None;}
        }
        public void PlaySkill(int index)
        {
            if(proceduralFallback){PlayFallback(index<=0?new Vector3(.42f,.04f,0):new Vector3(.18f,.12f,.28f),index<=0?new Vector3(0,-24,-8):new Vector3(0,38,-16));return;}
            var type=index<=0?BattleAnimationType.Skill01:BattleAnimationType.Skill02;
            if(ResolveStateHash(type)==0){PlayFallback(index<=0?new Vector3(.42f,.04f,0):new Vector3(.18f,.12f,.28f),index<=0?new Vector3(0,-24,-8):new Vector3(0,38,-16));return;}
            Play(type);BeginImpact(index<=0?skill01ImpactNormalizedTime:skill02ImpactNormalizedTime);
        }
        public void PlayGuard()=>PlayOrFallback(BattleAnimationType.Guard,guardFallback,new Vector3(0,-.12f,0),Vector3.zero);
        public void PlayEvade()=>PlayOrFallback(BattleAnimationType.Evade,evadeFallback,new Vector3(.65f,0,-.15f),Vector3.zero);
        public void PlayParry()=>PlayOrFallback(BattleAnimationType.Parry,parryFallback,new Vector3(.18f,0,0),new Vector3(0,-16,0));
        public void PlayHit(){if(proceduralFallback||ResolveStateHash(BattleAnimationType.Hit)==0)PlayFallback(new Vector3(-.16f,0,0),new Vector3(0,0,12));else Play(BattleAnimationType.Hit);}
        public void PlayDeath(){if(proceduralFallback||ResolveStateHash(BattleAnimationType.Death)==0)PlayFallback(new Vector3(0,-.35f,0),new Vector3(0,0,72),false);else Play(BattleAnimationType.Death);}
        public void PlayVictory()=>PlayOrFallback(BattleAnimationType.Victory,victoryFallback,Vector3.up*.08f,Vector3.zero);
        public void PlayBossAttack(string attackId)=>Play(attackId!=null&&attackId.Contains("02")?BattleAnimationType.BossAttack02:BattleAnimationType.BossAttack01);
        public void PlayBossBreak()=>Play(BattleAnimationType.BossBreak);
        public void ResetForBattle()
        {
            StopAllCoroutines();fallbackRoutine=impactRoutine=null;transform.position=origin;transform.rotation=originRotation;State=BattleActionAnimationState.None;
            if(animator){animator.enabled=!proceduralFallback;animator.speed=1;animator.applyRootMotion=false;if(animator.enabled){animator.Rebind();animator.Update(0);PlayIdle();}}ApplyCombatPose();
        }
        void Play(BattleAnimationType type)
        {
            if(proceduralFallback){if(type==BattleAnimationType.Idle)ApplyCombatPose();return;}
            if(!animator||!animator.runtimeAnimatorController||State==BattleActionAnimationState.Playing&&type==BattleAnimationType.Idle)return;
            animator.enabled=true;if(type!=BattleAnimationType.Idle){maintainIdle=false;SetBoolIfPresent("ForceIdle",false);}int hash=ResolveStateHash(type);if(hash==0)return;
            State=BattleActionAnimationState.Playing;animator.CrossFade(hash,crossFadeDuration,0);
        }
        int ResolveStateHash(BattleAnimationType type)
        {
            string[] names=type==BattleAnimationType.Idle?new[]{"1HIdle","1HCombatIdle","CombatIdle","UNCombatIdle","Idle","idle","idle1","idle1 0","battle poze","Take 001"}:
                type==BattleAnimationType.Skill01?new[]{"Skill01","atack1","attack1","attack"}:
                type==BattleAnimationType.Skill02?new[]{"Skill02","atack2","atack shield","attack2"}:
                type==BattleAnimationType.Hit?new[]{"Hit","gethit","hit"}:
                type==BattleAnimationType.Death?new[]{"Death","death","die"}:
                type==BattleAnimationType.Victory?new[]{"Victory","victory"}:new[]{type.ToString()};
            foreach(var name in names){int hash=Animator.StringToHash(name);if(animator.HasState(0,hash))return hash;}
            return 0;
        }
        void ConfigureIdleParameters()
        {
            SetBoolIfPresent("Idling",true);
            SetBoolIfPresent("ForceIdle",true);
            SetFloatIfPresent("MoveType",0f);
            if(animator.runtimeAnimatorController.name.IndexOf("FemalePlayer",StringComparison.OrdinalIgnoreCase)>=0)
                SetIntIfPresent("WeaponState",1);
        }
        void SetBoolIfPresent(string name,bool value){foreach(var p in animator.parameters)if(p.name==name&&p.type==AnimatorControllerParameterType.Bool){animator.SetBool(name,value);return;}}
        void SetFloatIfPresent(string name,float value){foreach(var p in animator.parameters)if(p.name==name&&p.type==AnimatorControllerParameterType.Float){animator.SetFloat(name,value);return;}}
        void SetIntIfPresent(string name,int value){foreach(var p in animator.parameters)if(p.name==name&&p.type==AnimatorControllerParameterType.Int){animator.SetInteger(name,value);return;}}
        void PlayOrFallback(BattleAnimationType type,bool fallback,Vector3 offset,Vector3 euler)
        {
            if(proceduralFallback){if(fallback)PlayFallback(offset,euler);return;}
            int hash=ResolveStateHash(type);if(animator&&hash!=0){Play(type);return;}
            if(fallback){if(fallbackRoutine!=null)StopCoroutine(fallbackRoutine);fallbackRoutine=StartCoroutine(Fallback(offset,euler));}
        }
        IEnumerator Fallback(Vector3 offset,Vector3 euler)
        {
            State=BattleActionAnimationState.Playing;Vector3 start=origin;Quaternion rot=originRotation,targetRot=originRotation*Quaternion.Euler(euler);
            float t=0;while(t<.2f){t+=Time.unscaledDeltaTime;float p=Mathf.Clamp01(t/.2f);transform.position=Vector3.Lerp(start,start+offset,p);transform.rotation=Quaternion.Slerp(rot,targetRot,p);yield return null;}
            Impact?.Invoke();yield return new WaitForSecondsRealtime(.12f);t=0;
            while(t<.2f){t+=Time.unscaledDeltaTime;float p=Mathf.Clamp01(t/.2f);transform.position=Vector3.Lerp(start+offset,start,p);transform.rotation=Quaternion.Slerp(targetRot,rot,p);yield return null;}
            State=BattleActionAnimationState.Completed;ActionFinished?.Invoke();fallbackRoutine=null;
        }
        void PlayFallback(Vector3 offset,Vector3 euler,bool recover=true)
        {
            if(fallbackRoutine!=null)StopCoroutine(fallbackRoutine);fallbackRoutine=StartCoroutine(FallbackAction(offset,euler,recover));
        }
        IEnumerator FallbackAction(Vector3 offset,Vector3 euler,bool recover)
        {
            State=BattleActionAnimationState.Playing;Vector3 start=origin;Quaternion rot=originRotation,targetRot=rot*Quaternion.Euler(euler);float t=0;
            while(t<.22f){t+=Time.unscaledDeltaTime;float p=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.22f));transform.position=Vector3.Lerp(start,start+offset,p);transform.rotation=Quaternion.Slerp(rot,targetRot,p);yield return null;}
            State=BattleActionAnimationState.Impact;Impact?.Invoke();yield return new WaitForSecondsRealtime(.12f);
            if(recover){t=0;while(t<.22f){t+=Time.unscaledDeltaTime;float p=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.22f));transform.position=Vector3.Lerp(start+offset,start,p);transform.rotation=Quaternion.Slerp(targetRot,rot,p);yield return null;}ApplyCombatPose();}
            State=BattleActionAnimationState.Completed;ActionFinished?.Invoke();fallbackRoutine=null;
        }
        void FindFallbackBones(Transform root)
        {
            foreach(var child in root.GetComponentsInChildren<Transform>(true))
            {
                string n=child.name.ToLowerInvariant();if(n=="upperarm_l")upperArmL=child;else if(n=="upperarm_r")upperArmR=child;else if(n=="lowerarm_l")lowerArmL=child;else if(n=="lowerarm_r")lowerArmR=child;
            }
            if(upperArmL)upperArmLOrigin=upperArmL.localRotation;if(upperArmR)upperArmROrigin=upperArmR.localRotation;if(lowerArmL)lowerArmLOrigin=lowerArmL.localRotation;if(lowerArmR)lowerArmROrigin=lowerArmR.localRotation;
        }
        void ApplyCombatPose()
        {
            if(!proceduralFallback)return;
            if(upperArmL)upperArmL.localRotation=upperArmLOrigin*Quaternion.Euler(0,0,-52);
            if(upperArmR)upperArmR.localRotation=upperArmROrigin*Quaternion.Euler(0,0,52);
            if(lowerArmL)lowerArmL.localRotation=lowerArmLOrigin*Quaternion.Euler(0,0,-18);
            if(lowerArmR)lowerArmR.localRotation=lowerArmROrigin*Quaternion.Euler(0,0,18);
        }
        void BeginImpact(float normalized){if(impactRoutine!=null)StopCoroutine(impactRoutine);impactRoutine=StartCoroutine(WaitForImpact(normalized));}
        IEnumerator WaitForImpact(float normalized)
        {
            float timeout=1.2f,elapsed=0;yield return null;
            while(elapsed<timeout){elapsed+=Time.unscaledDeltaTime;var info=animator.GetCurrentAnimatorStateInfo(0);if(info.normalizedTime>=normalized){State=BattleActionAnimationState.Impact;Impact?.Invoke();break;}yield return null;}
            State=BattleActionAnimationState.Recovering;while(elapsed<timeout){elapsed+=Time.unscaledDeltaTime;if(animator.GetCurrentAnimatorStateInfo(0).normalizedTime>=.95f)break;yield return null;}
            State=BattleActionAnimationState.Completed;ActionFinished?.Invoke();impactRoutine=null;
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void LogDiagnostics(string characterId,string setName)
        {
            Debug.Log($"[BattleAnimation] {characterId} Animator={!!animator}, Controller={(animator&&animator.runtimeAnimatorController?animator.runtimeAnimatorController.name:"None")}, Avatar={(animator&&animator.avatar?animator.avatar.name:"None")}, Valid={(animator&&animator.avatar&&animator.avatar.isValid)}, Human={(animator&&animator.avatar&&animator.avatar.isHuman)}, Set={setName}");
        }
#endif
    }
}
