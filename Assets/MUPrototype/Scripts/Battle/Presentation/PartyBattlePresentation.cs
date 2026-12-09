using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Runtime;
using DG.Tweening;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    public enum SkillVfxMotion { Attached, Impact, Projectile }

    [Serializable] public sealed class CharacterViewBinding
    {
        public string characterId;
        public Transform viewRoot,characterCenter,castPoint,weaponPoint,projectilePoint,hitPoint;
        public Animator animator;
    }

    [Serializable] public sealed class SkillVfxBinding
    {
        public string ownerId,skillId;
        public GameObject castPrefab,impactPrefab;
        public SkillVfxMotion motion;
        [Min(.05f)] public float lifetime=1.5f,projectileDuration=.35f;
        public Vector3 castOffset,impactOffset;
    }

    [RequireComponent(typeof(PartyBattleController))]
    public sealed class PartyBattlePresentation : MonoBehaviour
    {
        [SerializeField] CharacterViewBinding[] characterViews;
        [SerializeField] Transform bossRoot,bossHitPoint;
        [SerializeField] Animator bossAnimator;
        [SerializeField] SkillVfxBinding[] skillVfx;
        [Header("Skill camera focus")]
        [SerializeField] Camera battleCamera;
        [SerializeField, Min(.05f)] float cameraFocusDuration=.38f,cameraReturnDuration=.32f;
        [SerializeField, Min(1f)] float cameraFocusDistance=9f;
        [SerializeField, Range(15f,60f)] float cameraFocusFov=45f;
        [SerializeField] Vector3 cameraTargetOffset=new Vector3(0,1.25f,0);
        PartyBattleController battle;
        readonly Dictionary<string,CharacterViewBinding> views=new Dictionary<string,CharacterViewBinding>();
        readonly Dictionary<string,BattleAnimationController> animationControllers=new Dictionary<string,BattleAnimationController>();
        readonly Dictionary<string,SkillVfxBinding> vfxBySkill=new Dictionary<string,SkillVfxBinding>();
        readonly List<GameObject> liveVfx=new List<GameObject>();
        readonly List<GameObject> resonanceLinks=new List<GameObject>();
        readonly List<GameObject> endingMarks=new List<GameObject>();
        readonly Dictionary<string,Vector3> origins=new Dictionary<string,Vector3>();
        readonly Dictionary<string,Quaternion> rotations=new Dictionary<string,Quaternion>();
        Coroutine projectileRoutine;
        GameObject casterRing;
        bool timedSkillPresentationPlayed;
        readonly Dictionary<WeakPointType,Transform> weakPointAnchors=new Dictionary<WeakPointType,Transform>();
        Vector3 cameraHomePosition;Quaternion cameraHomeRotation;float cameraHomeFov;Sequence cameraSequence;bool bossIdleExpected;float bossIdleCheckAt;
        public string BossCurrentClipName
        {
            get
            {
                if(!bossAnimator||!bossAnimator.isActiveAndEnabled)return string.Empty;
                var clips=bossAnimator.GetCurrentAnimatorClipInfo(0);
                return clips.Length>0&&clips[0].clip?clips[0].clip.name:string.Empty;
            }
        }

        public bool TryGetDamageNumberPosition(string targetId, out Vector3 worldPosition)
        {
            if (targetId == "boss" || battle != null && battle.Boss != null && targetId == battle.Boss.UnitId)
            {
                Transform target = bossHitPoint ? bossHitPoint : bossRoot;
                if (!target) { worldPosition = default; return false; }
                worldPosition = DamageNumberPosition(target, false);
                return true;
            }
            if (views.TryGetValue(targetId, out var view) && view.viewRoot)
            {
                worldPosition = DamageNumberPosition(view.viewRoot, true);
                return true;
            }
            worldPosition = default;
            return false;
        }

        static Vector3 DamageNumberPosition(Transform root, bool aboveHead)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return root.position + Vector3.up * (aboveHead ? 2.2f : 1.5f);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            if (aboveHead) return new Vector3(bounds.center.x, bounds.max.y + Mathf.Max(.2f, bounds.size.y * .08f), bounds.center.z);
            return new Vector3(bounds.center.x, Mathf.Lerp(bounds.center.y, bounds.max.y, .55f), bounds.center.z);
        }

        void Update()
        {
            if(!bossIdleExpected||!bossAnimator||!bossAnimator.isActiveAndEnabled||Time.unscaledTime<bossIdleCheckAt)return;
            bossIdleCheckAt=Time.unscaledTime+.2f;
            var clips=bossAnimator.GetCurrentAnimatorClipInfo(0);bool idle=clips.Length>0;
            for(int i=0;i<clips.Length;i++)if(!clips[i].clip||clips[i].clip.name.IndexOf("idle",StringComparison.OrdinalIgnoreCase)<0){idle=false;break;}
            if(!idle)PlayBossIdle();
        }

        void Start()
        {
            battle=GetComponent<PartyBattleController>();
            if(!ValidateAndBind())return;
            battleCamera=battleCamera?battleCamera:Camera.main;
            if(battleCamera){cameraHomePosition=battleCamera.transform.position;cameraHomeRotation=battleCamera.transform.rotation;cameraHomeFov=battleCamera.fieldOfView;}
            battle.PhaseChanged+=OnPhaseChanged;battle.ReactionResolved+=OnReactionResolved;
            battle.TeamSkillStarted+=OnTeamSkillStarted;battle.TeamSkillCompleted+=OnTeamSkillCompleted;
            battle.TeamSkillImpact+=OnTeamSkillImpact;
            battle.PlayerSkillWindupStarted+=OnSkillCameraFocus;battle.PlayerSkillImpact+=RestoreSkillCamera;
            battle.PlayerSkillInputRecorded+=OnPlayerSkillInputRecorded;
            battle.CollapseResponseSucceeded+=OnCollapseResponseSucceeded;
            battle.TraumaChanged+=OnTraumaChanged;
            battle.ResonanceSkillResolved+=OnResonanceSkillResolved;
            CreateCasterRing();
            CreateWeakPointAnchors();
        }

        public Transform GetWeakPointAnchor(WeakPointType type)
        {
            weakPointAnchors.TryGetValue(type,out var anchor);return anchor?anchor:bossRoot;
        }

        public void PlayTraumaCutsceneReaction()
        {
            // The party reels from the area hit while the Black Knight braces
            // himself, visually separating his resolve from the other victims.
            foreach(var pair in animationControllers)
            {
                if(battle.Party.Find(pair.Key)?.IsAlive!=true)continue;
                SetAnimatorEnabled(pair.Key,true);
                if(pair.Key=="black_knight")pair.Value.PlayGuard();else pair.Value.PlayHit();
                StartCoroutine(StopCharacterAnimator(pair.Key,2.1f));
            }
        }

        void CreateWeakPointAnchors()
        {
            weakPointAnchors.Clear();if(!bossRoot)return;
            var renderers=bossRoot.GetComponentsInChildren<Renderer>(true);Bounds bounds=new Bounds(bossRoot.position,Vector3.one*3);
            if(renderers.Length>0){bounds=renderers[0].bounds;for(int i=1;i<renderers.Length;i++)bounds.Encapsulate(renderers[i].bounds);}
            float armY=Mathf.Lerp(bounds.center.y,bounds.max.y,.38f);
            CreateWeakPointAnchor(WeakPointType.Arm,"WeakPoint_LeftArm",new Vector3(Mathf.Lerp(bounds.center.x,bounds.min.x,.72f),armY,bounds.center.z));
            CreateWeakPointAnchor(WeakPointType.Side,"WeakPoint_RightArm",new Vector3(Mathf.Lerp(bounds.center.x,bounds.max.x,.72f),armY,bounds.center.z));
            CreateWeakPointAnchor(WeakPointType.Core,"WeakPoint_Heart",new Vector3(bounds.center.x,Mathf.Lerp(bounds.center.y,bounds.max.y,.32f),bounds.center.z));
        }

        void CreateWeakPointAnchor(WeakPointType type,string anchorName,Vector3 position)
        {
            var go=new GameObject(anchorName);go.transform.SetParent(bossRoot,true);go.transform.position=position;weakPointAnchors[type]=go.transform;
        }
        bool ValidateAndBind()
        {
            bool valid=true;views.Clear();animationControllers.Clear();vfxBySkill.Clear();
            if(characterViews==null||characterViews.Length!=3){Debug.LogError("[BattleBinding] 정확히 세 개의 CharacterView 바인딩이 필요합니다.",this);return false;}
            var animatorSet=new HashSet<Animator>();
            foreach(var entry in characterViews)
            {
                if(entry==null||string.IsNullOrWhiteSpace(entry.characterId)||!entry.viewRoot){Debug.LogError("[BattleBinding] CharacterId 또는 ViewRoot가 누락되었습니다.",this);valid=false;continue;}
                if(views.ContainsKey(entry.characterId)){Debug.LogError($"[BattleBinding] 중복 CharacterId: {entry.characterId}",entry.viewRoot);valid=false;continue;}
                entry.animator=entry.animator?entry.animator:entry.viewRoot.GetComponentInChildren<Animator>(true);
                if(!entry.animator||!entry.animator.runtimeAnimatorController)Debug.LogWarning($"[BattleBinding] {entry.characterId}: Animator/Controller 없음 — 해당 캐릭터만 절차형 전투 모션을 사용합니다.",entry.viewRoot);
                else if(!animatorSet.Add(entry.animator)){Debug.LogError($"[BattleBinding] {entry.characterId}: 다른 캐릭터와 Animator를 공유합니다.",entry.animator);valid=false;continue;}
                entry.characterCenter=entry.characterCenter?entry.characterCenter:entry.viewRoot;
                entry.castPoint=entry.castPoint?entry.castPoint:entry.characterCenter;entry.weaponPoint=entry.weaponPoint?entry.weaponPoint:entry.characterCenter;
                entry.projectilePoint=entry.projectilePoint?entry.projectilePoint:entry.castPoint;entry.hitPoint=entry.hitPoint?entry.hitPoint:entry.characterCenter;
                var controller=entry.viewRoot.GetComponent<BattleAnimationController>()??entry.viewRoot.gameObject.AddComponent<BattleAnimationController>();
                views.Add(entry.characterId,entry);animationControllers.Add(entry.characterId,controller);
                origins.Add(entry.characterId,entry.viewRoot.position);rotations.Add(entry.characterId,entry.viewRoot.rotation);
                if(entry.animator){entry.animator.applyRootMotion=false;entry.animator.enabled=true;controller.ReturnToIdle();}
            }
            if(!bossRoot){Debug.LogError("[BattleBinding] BossRoot 누락",this);valid=false;}
            bossAnimator=bossAnimator?bossAnimator:bossRoot?bossRoot.GetComponentInChildren<Animator>(true):null;
            bossHitPoint=bossHitPoint?bossHitPoint:bossRoot;
            if(!bossAnimator)Debug.LogWarning("[BattleBinding] Boss Animator가 없어 피격 모션 없이 진행합니다.",this);
            else{bossAnimator.applyRootMotion=false;bossAnimator.enabled=true;PlayBossIdle();}
            foreach(var binding in skillVfx??Array.Empty<SkillVfxBinding>())
            {
                if(binding==null||string.IsNullOrWhiteSpace(binding.ownerId)||string.IsNullOrWhiteSpace(binding.skillId))continue;
                string key=Key(binding.ownerId,binding.skillId);if(vfxBySkill.ContainsKey(key)){Debug.LogError($"[BattleBinding] 중복 VFX: {key}",this);valid=false;}else vfxBySkill.Add(key,binding);
            }
            foreach(var unit in battle.Party.Units)
            {
                if(!views.ContainsKey(unit.UnitId)){Debug.LogError($"[BattleBinding] CharacterView 누락: {unit.UnitId}",this);valid=false;}
                if(unit.Skills.Count!=2){Debug.LogError($"[BattleBinding] {unit.UnitId}: 액티브 스킬이 2개가 아닙니다.",this);valid=false;}
                foreach(var skill in unit.Skills)if(!vfxBySkill.ContainsKey(Key(unit.UnitId,skill.Id)))Debug.LogError($"[BattleBinding] VFX 누락: {unit.UnitId}/{skill.Id}",this);
            }
            return valid&&views.Count==3&&bossRoot;
        }
        void OnDisable()
        {
            if(battle){battle.PhaseChanged-=OnPhaseChanged;battle.ReactionResolved-=OnReactionResolved;battle.TeamSkillStarted-=OnTeamSkillStarted;battle.TeamSkillImpact-=OnTeamSkillImpact;battle.TeamSkillCompleted-=OnTeamSkillCompleted;battle.PlayerSkillWindupStarted-=OnSkillCameraFocus;battle.PlayerSkillImpact-=RestoreSkillCamera;battle.PlayerSkillInputRecorded-=OnPlayerSkillInputRecorded;battle.CollapseResponseSucceeded-=OnCollapseResponseSucceeded;battle.TraumaChanged-=OnTraumaChanged;battle.ResonanceSkillResolved-=OnResonanceSkillResolved;}
            cameraSequence?.Kill();
            StopAllCoroutines();ClearVfx();ClearResonanceLinks();ClearEndingMarks();Time.timeScale=1;
        }
        void OnPhaseChanged(BattlePhase previous,BattlePhase next)
        {
            if(next==BattlePhase.Initializing){timedSkillPresentationPlayed=false;SetCasterRing(null);ClearVfx();ClearResonanceLinks();ClearEndingMarks();foreach(var pair in animationControllers){pair.Value.ResetForBattle();SetAnimatorEnabled(pair.Key,true);pair.Value.ReturnToIdle();}RestoreTransforms();PlayBossIdle();}
            else if(next==BattlePhase.PlayerActionWindup)
            {
                timedSkillPresentationPlayed=false;SetCasterRing(battle.CurrentActor?.UnitId);
                // A timing skill is presented on the actual pointer/touch input. Non-timing
                // and auto-resolved skills keep their windup presentation.
                if(battle.PendingActiveCommand.Type!=ActiveCommandType.SingleTiming)PlayPlayerSkill();
            }
            else if(next==BattlePhase.PlayerActionImpact)
            {
                // No-input timeout fallback: the animation and VFX still share one frame.
                if(battle.PendingActiveCommand.Type==ActiveCommandType.SingleTiming&&!timedSkillPresentationPlayed)PlayTimedSkillPresentation();
                else if(!timedSkillPresentationPlayed)SpawnImpact();
                if(battle.PendingSkill?.Effect==SkillEffectType.Damage)PlayBossHit();
            }
            else if(next==BattlePhase.PlayerActionRecovery||next==BattlePhase.PlayerCommand||next==BattlePhase.TurnSelection)SetCasterRing(null);
            else if(next==BattlePhase.EnemyAttackWindup)PlayBoss("attack","skill");
            else if(next==BattlePhase.Stagger)PlayBoss("break","stun","hit","damage","pain");
            else if(next==BattlePhase.Victory){ClearVfx();PlayBoss("death","die");if(battle.FinalResonanceCompleted)CreateStabilizedTraumaScar();}
            else if(next==BattlePhase.Defeat){ClearVfx();foreach(var c in animationControllers.Values)c.PlayDeath();}
        }
        void PlayPlayerSkill()
        {
            var actor=battle.CurrentActor;if(actor==null||!views.TryGetValue(actor.UnitId,out var view)||!animationControllers.TryGetValue(actor.UnitId,out var controller)){Debug.LogError($"[BattleBinding] 시전자 View 불일치: {actor?.UnitId}",this);return;}
            int index=battle.PendingSkillIndex;SetAnimatorEnabled(actor.UnitId,true);controller.PlaySkill(index);
            StartCoroutine(StopCharacterAnimator(actor.UnitId,1.15f));
            if(vfxBySkill.TryGetValue(Key(actor.UnitId,battle.PendingSkill.Id),out var binding))
            {
                Spawn(binding.castPrefab,Anchor(view,binding.motion),binding.castOffset,binding.lifetime);
                if(binding.motion==SkillVfxMotion.Projectile&&binding.impactPrefab)projectileRoutine=StartCoroutine(Projectile(binding,view));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.Log($"[SkillBinding] Round={battle.RoundNumber} CharacterId={actor.UnitId} Character={actor.DisplayName} SkillId={battle.PendingSkill.Id} Skill={battle.PendingSkill.DisplayName} Animator={view.animator.name} CastVFX={(binding.castPrefab?binding.castPrefab.name:"None")} ImpactVFX={(binding.impactPrefab?binding.impactPrefab.name:"None")} Target={battle.Boss.UnitId}");
#endif
            }
        }
        void OnPlayerSkillInputRecorded(SkillActiveCommandResult result)
        {
            if(timedSkillPresentationPlayed)return;
            PlayTimedSkillPresentation();
        }
        void PlayTimedSkillPresentation()
        {
            var actor=battle.CurrentActor;
            if(actor==null||battle.PendingSkill==null)return;
            timedSkillPresentationPlayed=true;
            if(views.TryGetValue(actor.UnitId,out var view)&&animationControllers.TryGetValue(actor.UnitId,out var controller))
            {
                SetAnimatorEnabled(actor.UnitId,true);controller.PlaySkill(battle.PendingSkillIndex);
                StartCoroutine(StopCharacterAnimator(actor.UnitId,1.15f));
                if(vfxBySkill.TryGetValue(Key(actor.UnitId,battle.PendingSkill.Id),out var binding))
                    Spawn(binding.castPrefab,Anchor(view,binding.motion),binding.castOffset,binding.lifetime);
            }
            // The click/touch is the impact cue: place the skill-like effect on the boss
            // (or the selected ally for healing) on exactly the same frame as animation start.
            SpawnImpact(true);
        }
        void OnSkillCameraFocus(SkillData skill)
        {
            var actor=battle.CurrentActor;if(!battleCamera||actor==null||!views.TryGetValue(actor.UnitId,out var view))return;
            cameraSequence?.Kill();
            Vector3 actorTarget=view.characterCenter.position+cameraTargetOffset;
            Vector3 bossTarget=(bossHitPoint?bossHitPoint:bossRoot).position+cameraTargetOffset*.35f;
            Vector3 target=Vector3.Lerp(actorTarget,bossTarget,.5f);
            float separation=Vector3.Distance(actorTarget,bossTarget);
            float halfFov=cameraFocusFov*.5f*Mathf.Deg2Rad;
            float fitDistance=separation*.65f/Mathf.Max(.1f,Mathf.Tan(halfFov));
            float distance=Mathf.Max(cameraFocusDistance,fitDistance);
            Vector3 desired=target-battleCamera.transform.forward*distance;
            Quaternion look=Quaternion.LookRotation(target-desired,Vector3.up);
            Quaternion rotationStart=battleCamera.transform.rotation;
            cameraSequence=DOTween.Sequence().SetUpdate(true)
                .Join(DOTween.To(()=>battleCamera.transform.position,x=>battleCamera.transform.position=x,desired,cameraFocusDuration).SetEase(Ease.InOutCubic))
                .Join(DOTween.To(()=>0f,t=>battleCamera.transform.rotation=Quaternion.Slerp(rotationStart,look,t),1f,cameraFocusDuration).SetEase(Ease.InOutCubic))
                .Join(DOTween.To(()=>battleCamera.fieldOfView,x=>battleCamera.fieldOfView=x,cameraFocusFov,cameraFocusDuration).SetEase(Ease.OutCubic));
        }
        void RestoreSkillCamera()
        {
            if(!battleCamera)return;cameraSequence?.Kill();Quaternion rotationStart=battleCamera.transform.rotation;
            cameraSequence=DOTween.Sequence().SetUpdate(true)
                .Join(DOTween.To(()=>battleCamera.transform.position,x=>battleCamera.transform.position=x,cameraHomePosition,cameraReturnDuration).SetEase(Ease.InOutCubic))
                .Join(DOTween.To(()=>0f,t=>battleCamera.transform.rotation=Quaternion.Slerp(rotationStart,cameraHomeRotation,t),1f,cameraReturnDuration).SetEase(Ease.InOutCubic))
                .Join(DOTween.To(()=>battleCamera.fieldOfView,x=>battleCamera.fieldOfView=x,cameraHomeFov,cameraReturnDuration).SetEase(Ease.InOutCubic));
        }
        void SpawnImpact(bool includeProjectile=false)
        {
            var actor=battle.CurrentActor;if(actor==null||battle.PendingSkill==null)return;
            if(vfxBySkill.TryGetValue(Key(actor.UnitId,battle.PendingSkill.Id),out var binding)&&(includeProjectile||binding.motion!=SkillVfxMotion.Projectile))
            {
                Transform target=battle.PendingSkill.Effect==SkillEffectType.Heal&&battle.PendingTarget!=null&&views.TryGetValue(battle.PendingTarget.UnitId,out var targetView)?targetView.characterCenter:bossHitPoint;
                Spawn(binding.impactPrefab,target,binding.impactOffset,binding.lifetime);
            }
        }
        IEnumerator Projectile(SkillVfxBinding binding,CharacterViewBinding view)
        {
            var prefab=binding.castPrefab?binding.castPrefab:binding.impactPrefab;if(!prefab)yield break;
            var projectile=Instantiate(prefab,view.projectilePoint.position+binding.castOffset,view.projectilePoint.rotation);liveVfx.Add(projectile);
            Vector3 start=projectile.transform.position,end=bossHitPoint.position+binding.impactOffset;float t=0,d=Mathf.Max(.05f,binding.projectileDuration);
            while(t<d&&projectile){t+=Time.unscaledDeltaTime;projectile.transform.position=Vector3.Lerp(start,end,Mathf.Clamp01(t/d));yield return null;}
            if(projectile){liveVfx.Remove(projectile);Destroy(projectile);}Spawn(binding.impactPrefab,bossHitPoint,binding.impactOffset,binding.lifetime);projectileRoutine=null;
        }
        void OnReactionResolved(ReactionOutcome outcome)
        {
            if(battle.ReactionTarget!=null&&animationControllers.TryGetValue(battle.ReactionTarget.UnitId,out var controller))
            {
                bool success=outcome.Timing==TimingResult.Success||outcome.Timing==TimingResult.Perfect;
                SetAnimatorEnabled(battle.ReactionTarget.UnitId,true);
                if(outcome.ReceivedDamage>0)controller.PlayHit();else if(success&&outcome.ResolvedReaction==ReactionType.Guard)controller.PlayGuard();else if(success&&outcome.ResolvedReaction==ReactionType.Dodge)controller.PlayEvade();else if(success)controller.PlayParry();
                StartCoroutine(StopCharacterAnimator(battle.ReactionTarget.UnitId,.9f));
            }
        }
        void OnCollapseResponseSucceeded(int step)
        {
            if(step==0&&views.TryGetValue("black_knight",out var knight)&&views.TryGetValue("dark_wizard",out var wizard)&&bossRoot)
            {
                Vector3 direction=(bossRoot.position-wizard.viewRoot.position).normalized;
                TweenOutAndBack(knight.viewRoot,wizard.viewRoot.position+direction*1.2f);
            }
            else if(step==1&&views.TryGetValue("fairy",out var fairy))
            {
                foreach(var pair in views)
                {
                    if(pair.Key=="fairy"||battle.Party.Find(pair.Key)?.IsAlive!=true)continue;
                    Vector3 safe=Vector3.Lerp(pair.Value.viewRoot.position,fairy.viewRoot.position,.22f);
                    EnergyLink(fairy.characterCenter,pair.Value.characterCenter,new Color(.25f,1f,.62f,.9f));
                    TweenOutAndBack(pair.Value.viewRoot,safe);
                }
            }
            else if(step==2&&views.TryGetValue("dark_wizard",out var mage))
            {
                if(views.TryGetValue("black_knight",out var knightLink))EnergyLink(knightLink.characterCenter,mage.weaponPoint,new Color(.3f,.65f,1f,.95f));
                if(views.TryGetValue("fairy",out var fairyLink))EnergyLink(fairyLink.characterCenter,mage.weaponPoint,new Color(.35f,1f,.62f,.95f));
            }
        }
        void OnTraumaChanged()
        {
            if(battle.Trauma.Phase!=TraumaPhase.ResonantSeal||resonanceLinks.Count>0)return;
            CreateResonanceLink("black_knight","dark_wizard",new Color(.3f,.65f,1f,.72f));
            CreateResonanceLink("dark_wizard","fairy",new Color(.35f,1f,.62f,.72f));
            CreateResonanceLink("fairy","black_knight",new Color(.7f,.5f,1f,.62f));
        }
        void OnResonanceSkillResolved()
        {
            if(!views.TryGetValue("dark_wizard",out var mage)||!bossHitPoint)return;
            if(views.TryGetValue("black_knight",out var knight))EnergyLink(knight.characterCenter,mage.weaponPoint,new Color(.1f,.12f,.18f,1f));
            if(views.TryGetValue("fairy",out var fairy))EnergyLink(fairy.characterCenter,mage.weaponPoint,new Color(1f,.78f,.2f,1f));
            EnergyLink(mage.weaponPoint,bossHitPoint,new Color(.55f,.12f,.8f,1f));
            EnergyLink(mage.weaponPoint,bossHitPoint,new Color(1f,.68f,.12f,.75f));
            var core=GameObject.CreatePrimitive(PrimitiveType.Sphere);core.name="ResonanceCoreBreak";var collider=core.GetComponent<Collider>();if(collider)Destroy(collider);
            core.transform.position=bossHitPoint.position;core.transform.localScale=Vector3.one*.12f;liveVfx.Add(core);
            var renderer=core.GetComponent<Renderer>();var shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color");if(renderer&&shader){renderer.material=new Material(shader);renderer.material.color=new Color(.45f,.05f,.65f,1f);}
            core.transform.DOScale(Vector3.one*1.8f,.35f).SetEase(Ease.OutExpo).SetUpdate(true).OnComplete(()=>{if(core){liveVfx.Remove(core);Destroy(core);}});
            PlayBoss("break","stun","hit","damage");
        }
        void CreateResonanceLink(string fromId,string toId,Color color)
        {
            if(!views.TryGetValue(fromId,out var from)||!views.TryGetValue(toId,out var to))return;
            var go=new GameObject($"ResonanceLink_{fromId}_{toId}",typeof(LineRenderer),typeof(ResonanceLinkView));
            go.GetComponent<ResonanceLinkView>().Configure(from.characterCenter,to.characterCenter,color);resonanceLinks.Add(go);
        }
        void ClearResonanceLinks(){foreach(var link in resonanceLinks)if(link)Destroy(link);resonanceLinks.Clear();}
        void TweenOutAndBack(Transform target,Vector3 destination)
        {
            if(!target)return;target.DOKill();Vector3 home=target.position;
            foreach(var pair in views)if(pair.Value.viewRoot==target&&origins.TryGetValue(pair.Key,out var origin)){home=origin;break;}
            DOTween.Sequence().SetUpdate(true).Append(target.DOMove(destination,.28f).SetEase(Ease.OutCubic)).AppendInterval(.55f).Append(target.DOMove(home,.32f).SetEase(Ease.InOutCubic));
        }
        void EnergyLink(Transform from,Transform to,Color color)
        {
            if(!from||!to)return;var go=new GameObject("CollapseResonanceLink",typeof(LineRenderer));liveVfx.Add(go);
            var line=go.GetComponent<LineRenderer>();line.positionCount=2;line.SetPosition(0,from.position);line.SetPosition(1,to.position);line.startWidth=.07f;line.endWidth=.025f;
            var shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color");if(shader){line.material=new Material(shader);line.material.color=color;}
            line.startColor=line.endColor=color;StartCoroutine(DestroyAfter(go,1.1f));
        }
        void OnTeamSkillStarted()
        {
            foreach(var pair in animationControllers)if(battle.Party.Find(pair.Key)?.IsAlive==true){SetAnimatorEnabled(pair.Key,true);pair.Value.PlaySkill(1);}
            if(battle.Trauma.Phase!=TraumaPhase.ResonantSeal||!bossRoot)return;
            Vector3 center=bossRoot.position;Vector3[] points={center+new Vector3(-1.7f,.04f,-1.05f),center+new Vector3(1.7f,.04f,-1.05f),center+new Vector3(0,.04f,1.8f)};
            Color[] colors={new Color(.08f,.1f,.15f,1f),new Color(1f,.78f,.2f,1f),new Color(.55f,.15f,.8f,1f)};
            for(int i=0;i<3;i++)CreateSealNode(points[i],colors[i]);
            for(int i=0;i<3;i++)CreateStaticLink(points[i],points[(i+1)%3],new Color(1f,.72f,.2f,.9f),.1f);
        }
        void OnTeamSkillImpact()
        {
            if(!battle.FinalResonanceCompleted||!bossHitPoint)return;
            var compressed=CreatePrimitiveVfx(PrimitiveType.Sphere,"CompressedCrimsonCalamity",bossHitPoint.position,Vector3.one*2.8f,new Color(.38f,.01f,.04f,1f));
            compressed.transform.DOScale(Vector3.one*.06f,.55f).SetEase(Ease.InExpo).SetUpdate(true);
            var bossShadow=CreatePrimitiveVfx(PrimitiveType.Capsule,"BossSilhouette",bossRoot.position,Vector3.one*1.25f,new Color(.08f,0,.02f,.9f));
            var calamityShadow=CreatePrimitiveVfx(PrimitiveType.Capsule,"PastCalamitySilhouette",bossRoot.position+Vector3.up*.15f,Vector3.one*1.65f,new Color(.28f,0,.08f,.65f));
            DOTween.Sequence().SetUpdate(true).AppendInterval(.28f).Append(bossShadow.transform.DOScale(Vector3.zero,.48f)).Join(calamityShadow.transform.DOScale(Vector3.zero,.48f)).Join(compressed.transform.DOScale(Vector3.zero,.48f));
        }
        void OnTeamSkillCompleted(){foreach(var pair in animationControllers)if(battle.Party.Find(pair.Key)?.IsAlive==true)pair.Value.ReturnToIdle();}
        void CreateSealNode(Vector3 position,Color color)
        {
            var node=CreatePrimitiveVfx(PrimitiveType.Cylinder,"TripleSealNode",position,new Vector3(.45f,.025f,.45f),color);
            node.transform.DOScale(new Vector3(1.05f,.025f,1.05f),.45f).SetEase(Ease.OutBack).SetUpdate(true);
        }
        void CreateStaticLink(Vector3 from,Vector3 to,Color color,float width)
        {
            var go=new GameObject("TripleSealLightPath",typeof(LineRenderer));liveVfx.Add(go);var line=go.GetComponent<LineRenderer>();line.positionCount=2;line.SetPosition(0,from);line.SetPosition(1,to);line.startWidth=line.endWidth=width;
            var shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color");if(shader){line.material=new Material(shader);line.material.color=color;}line.startColor=line.endColor=color;
        }
        GameObject CreatePrimitiveVfx(PrimitiveType type,string objectName,Vector3 position,Vector3 scale,Color color)
        {
            var go=GameObject.CreatePrimitive(type);go.name=objectName;var collider=go.GetComponent<Collider>();if(collider)Destroy(collider);go.transform.position=position;go.transform.localScale=scale;liveVfx.Add(go);
            var renderer=go.GetComponent<Renderer>();var shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color");if(renderer&&shader){renderer.material=new Material(shader);renderer.material.color=color;}return go;
        }
        void CreateStabilizedTraumaScar()
        {
            if(!views.TryGetValue("dark_wizard",out var mage))return;
            CreateScarLine(mage.characterCenter,new[]{new Vector3(-.16f,.28f,0),new Vector3(.05f,.08f,-.01f),new Vector3(-.08f,-.12f,0),new Vector3(.14f,-.32f,0)},new Color(.015f,.005f,.02f,1f),.12f);
            CreateScarLine(mage.characterCenter,new[]{new Vector3(-.16f,.28f,-.005f),new Vector3(.05f,.08f,-.015f),new Vector3(-.08f,-.12f,-.005f),new Vector3(.14f,-.32f,-.01f)},new Color(.62f,.18f,.9f,1f),.035f);
        }
        void CreateScarLine(Transform parent,Vector3[] points,Color color,float width)
        {
            var go=new GameObject("StabilizedTraumaScar",typeof(LineRenderer));go.transform.SetParent(parent,false);endingMarks.Add(go);var line=go.GetComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=points.Length;line.SetPositions(points);line.startWidth=line.endWidth=width;
            var shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color");if(shader){line.material=new Material(shader);line.material.color=color;}line.startColor=line.endColor=color;
        }
        void ClearEndingMarks(){foreach(var mark in endingMarks)if(mark)Destroy(mark);endingMarks.Clear();}
        void PlayBossHit(){PlayBoss("hit","damage","pain");}
        void PlayBoss(params string[] tokens)
        {
            if(!bossAnimator||!bossAnimator.runtimeAnimatorController)return;bossIdleExpected=false;SetBossAnimator(true);
            bool terminal=tokens.Any(t=>string.Equals(t,"death",StringComparison.OrdinalIgnoreCase)||string.Equals(t,"die",StringComparison.OrdinalIgnoreCase));
            foreach(var clip in bossAnimator.runtimeAnimatorController.animationClips)if(tokens.Any(t=>clip.name.IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0)){bossAnimator.Play(clip.name,0,0);if(!terminal)StartCoroutine(StopBossAnimator(1.1f));return;}
            StartCoroutine(StopBossAnimator(.25f));
        }
        Transform Anchor(CharacterViewBinding view,SkillVfxMotion motion)=>motion==SkillVfxMotion.Projectile?view.projectilePoint:motion==SkillVfxMotion.Attached?view.castPoint:view.weaponPoint;
        void Spawn(GameObject prefab,Transform anchor,Vector3 offset,float lifetime){if(!prefab||!anchor)return;var go=Instantiate(prefab,anchor.position+offset,anchor.rotation);liveVfx.Add(go);StartCoroutine(DestroyAfter(go,lifetime));}
        IEnumerator DestroyAfter(GameObject go,float seconds){yield return new WaitForSecondsRealtime(Mathf.Max(.05f,seconds));if(go){liveVfx.Remove(go);Destroy(go);}}
        void ClearVfx(){foreach(var go in liveVfx)if(go)Destroy(go);liveVfx.Clear();projectileRoutine=null;}
        void RestoreTransforms(){foreach(var pair in views){pair.Value.viewRoot.position=origins[pair.Key];pair.Value.viewRoot.rotation=rotations[pair.Key];}}
        void SetAnimatorEnabled(string id,bool value){if(views.TryGetValue(id,out var view)&&view.animator)view.animator.enabled=value;}
        void SetBossAnimator(bool value){if(bossAnimator)bossAnimator.enabled=value;}
        void PlayBossIdle()
        {
            if(!bossAnimator||!bossAnimator.runtimeAnimatorController)return;
            bossIdleExpected=true;bossAnimator.enabled=true;
            foreach(var clip in bossAnimator.runtimeAnimatorController.animationClips)
                if(clip.name.IndexOf("idle",StringComparison.OrdinalIgnoreCase)>=0){bossAnimator.Play(clip.name,0,0);return;}
            bossAnimator.Rebind();bossAnimator.Update(0);
        }
        void CreateCasterRing()
        {
            casterRing=GameObject.CreatePrimitive(PrimitiveType.Cylinder);casterRing.name="ActiveCasterRing";
            var collider=casterRing.GetComponent<Collider>();if(collider)Destroy(collider);
            casterRing.transform.localScale=new Vector3(1.15f,.018f,1.15f);
            var renderer=casterRing.GetComponent<Renderer>();
            var shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color");
            if(renderer&&shader){renderer.material=new Material(shader);renderer.material.color=new Color(1f,.68f,.08f,.82f);}
            casterRing.SetActive(false);
        }
        void SetCasterRing(string actorId)
        {
            if(!casterRing)return;
            if(string.IsNullOrEmpty(actorId)||!views.TryGetValue(actorId,out var view)){casterRing.SetActive(false);return;}
            casterRing.transform.position=view.viewRoot.position+Vector3.up*.035f;casterRing.SetActive(true);
        }
        IEnumerator StopCharacterAnimator(string id,float delay){yield return new WaitForSecondsRealtime(delay);if(animationControllers.TryGetValue(id,out var controller))controller.ReturnToIdle();if(views.TryGetValue(id,out var view)){view.viewRoot.position=origins[id];view.viewRoot.rotation=rotations[id];}}
        IEnumerator StopBossAnimator(float delay){yield return new WaitForSecondsRealtime(delay);PlayBossIdle();}
        static string Key(string owner,string skill)=>owner+"/"+skill;
    }

    public sealed class ResonanceLinkView : MonoBehaviour
    {
        Transform from,to;LineRenderer line;
        public void Configure(Transform start,Transform end,Color color)
        {
            from=start;to=end;line=GetComponent<LineRenderer>();line.positionCount=2;line.startWidth=.045f;line.endWidth=.045f;
            var shader=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color");if(shader){line.material=new Material(shader);line.material.color=color;}
            line.startColor=line.endColor=color;LateUpdate();
        }
        void LateUpdate(){if(line&&from&&to){line.SetPosition(0,from.position);line.SetPosition(1,to.position);}}
    }
}
