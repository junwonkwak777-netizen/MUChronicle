using System.Linq;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Runtime;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    [RequireComponent(typeof(PartyBattleController))]
    public sealed class PartyBattleHud : MonoBehaviour
    {
        PartyBattleController battle;
        float displayedChaos;
        public bool IsPartyHudVisible=>battle!=null;
        public bool IsTimelineVisible=>false;
        public bool AreSkillButtonsVisible=>battle?.Phase==BattlePhase.PlayerCommand;
        public bool IsReactionChoiceVisible=>battle?.Phase==BattlePhase.ReactionChoice;
        public bool IsReactionGaugeVisible=>battle?.Phase==BattlePhase.EnemyAttackWindup||battle?.Phase==BattlePhase.ReactionTiming||battle?.Phase==BattlePhase.EnemyImpact||battle?.Phase==BattlePhase.ReactionResult;
        public bool HasLargeTapPanel=>false;
        public bool IsInputMarkerVisible=>IsReactionGaugeVisible&&battle!=null&&battle.InputNormalizedPosition.HasValue;
        public bool AreImpactAndCursorDistinct=>true;
        public bool IsTeamSkillVisible=>battle?.Chaos?.IsFull??false;

        void Awake()=>battle=GetComponent<PartyBattleController>();
        void Update(){if(battle?.Chaos!=null)displayedChaos=Mathf.MoveTowards(displayedChaos,battle.Chaos.Current,Time.unscaledDeltaTime*55f);}
        void OnGUI()
        {
            if(battle?.Party==null)return;
            var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/1920f,Screen.height/1080f,1));
            var box=new GUIStyle(GUI.skin.box){fontSize=20,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            var button=new GUIStyle(GUI.skin.button){fontSize=22,fontStyle=FontStyle.Bold,wordWrap=true};
            DrawParty(box);DrawTrauma(box);DrawChaos(box,button);DrawPhase(box,button);
            GUI.matrix=old;
        }
        void DrawTimeline(GUIStyle s)
        {
            GUI.Box(new Rect(560,18,800,64),GUIContent.none,s);
            for(int i=0;i<Mathf.Min(5,battle.Timeline.Count);i++)
            {
                var u=battle.Timeline[i];var old=GUI.color;if(u==battle.CurrentActor)GUI.color=new Color(1,.85f,.25f);
                GUI.Box(new Rect(575+i*154,29,142,42),u.DisplayName,s);GUI.color=old;
            }
        }
        void DrawParty(GUIStyle s)
        {
            int i=0;foreach(var u in battle.Party.Units)
            {
                var old=GUI.color;if(u==battle.ReactionTarget)GUI.color=new Color(1,.45f,.45f);else if(u==battle.CurrentActor)GUI.color=new Color(.65f,1,.65f);
                GUI.Box(new Rect(350+i*420,855,400,150),$"{(u==battle.ReactionTarget?"TARGET  ":"")}{u.DisplayName}\nHP {u.CurrentHp}/{u.MaxHp}\n{(u.IsAlive?(u==battle.CurrentActor?"CURRENT TURN":"READY"):"KO")}",s);
                GUI.color=old;i++;
            }
        }
        void DrawTrauma(GUIStyle s)
        {
            var t=battle.Trauma;var old=GUI.color;
            GUI.color=t.Phase==TraumaPhase.FearOfTheSeal?(t.Value>=100?new Color(1,.25f,.25f):new Color(.75f,.45f,.9f)):new Color(.25f,.9f,1);
            string penalty=t.TimingPenaltyActive?"판정 구간 -20%":"";
            string crisis=t.TeamSkillLocked?"합동기·엄호 잠금 / 처형 표식":"";
            GUI.Box(new Rect(25,110,315,180),$"쿤둔 — {t.StateName}\n{t.ResourceName} {t.Value}/100\n{penalty}\n{crisis}\n스킬: {t.SkillName}",s);GUI.color=old;
        }
        void DrawChaos(GUIStyle s,GUIStyle b)
        {
            GUI.Box(new Rect(660,720,600,105),$"CHAOS {(int)displayedChaos}/100",s);var old=GUI.color;GUI.color=new Color(.72f,.2f,1);
            GUI.Box(new Rect(700,780,520*(displayedChaos/100),20),GUIContent.none);GUI.color=old;
            if(battle.Chaos.IsFull)
            {
                GUI.enabled=battle.TeamSkillAvailable;
                if(GUI.Button(new Rect(1280,720,390,105),battle.TeamSkillAvailable?battle.TeamSkillDisplayName:$"합동기 잠금\n{battle.TeamSkillLockReason}",b))battle.StartTeamSkill();
                GUI.enabled=true;
            }
        }
        void DrawPhase(GUIStyle s,GUIStyle b)
        {
            if(battle.Phase==BattlePhase.PlayerCommand&&battle.CurrentActor!=null)
            {
                GUI.Box(new Rect(640,115,640,58),$"{battle.CurrentActor.DisplayName} — 행동을 직접 선택",s);
                int i=0;foreach(var skill in battle.CurrentActor.Skills)
                {
                    GUI.enabled=battle.CurrentActor.CanUse(skill);
                    if(GUI.Button(new Rect(480+i*500,205,460,105),$"{battle.SkillDisplayName(skill)}\nCD {battle.CurrentActor.GetCooldown(skill.Id)}",b))battle.SelectSkill(skill.Id);i++;
                }
                GUI.enabled=true;
                if(battle.CanProtectMarkedAlly&&GUI.Button(new Rect(690,340,540,115),"공격 포기 — 처형 표식 동료 보호",b))battle.ProtectMarkedAlly();
                if(battle.IsAwaitingHealTarget){i=0;foreach(var unit in battle.Party.LivingUnits){if(GUI.Button(new Rect(470+i*340,345,310,75),unit.DisplayName,b))battle.SelectHealTarget(unit.UnitId);i++;}}
            }
            if(battle.Phase==BattlePhase.EnemyAttackAnnouncement)DrawTelegraph(s);
            if(battle.Phase==BattlePhase.ReactionChoice)
            {
                GUI.Box(new Rect(600,115,720,62),"대응을 직접 선택 — 선택 전에는 진행되지 않습니다",s);
                DrawReactionButton(new Rect(285,215,390,145),ReactionType.Guard,"GUARD\n파티 보호 / 안정적",b);
                DrawReactionButton(new Rect(765,215,390,145),ReactionType.Dodge,"EVADE\n개인 회피 / 기동",b);
                DrawReactionButton(new Rect(1245,215,390,145),ReactionType.Parry,"PARRY\n사슬 파괴 / 고위험",b);
            }
            if(battle.Phase==BattlePhase.ReactionChoiceConfirmed)GUI.Box(new Rect(650,210,620,120),$"{battle.SelectedReaction} READY",s);
            if(IsReactionGaugeVisible)DrawGauge(s);
            if(battle.Phase==BattlePhase.ReactionResult&&battle.LastReaction.HasValue)DrawResult(s);
            if(battle.NotificationQueue.Current.HasValue)GUI.Box(new Rect(590,455,740,100),battle.NotificationQueue.Current.Value.Message,s);
            float delay=battle.Phase==BattlePhase.Victory?battle.VictoryPresentationDelay:battle.DefeatPresentationDelay;
            if((battle.Phase==BattlePhase.Victory||battle.Phase==BattlePhase.Defeat)&&battle.PhaseElapsed>=delay)
            {
                string title=battle.Phase==BattlePhase.Victory?"전투 승리":"전투 패배";
                if(GUI.Button(new Rect(700,350,520,170),$"{title}\n다시 시작",b))battle.RestartBattle();
            }
        }
        void DrawTelegraph(GUIStyle s)
        {
            var p=battle.ActivePattern;string type=p.HitCount>1?"광역·다단":"단일·물리";
            string guide=p.PatternId=="heavy_smash"?"가드: 파티 보호+팔 약점 | 회피: 개인만 생존 | 패링: 극소 판정":
                p.PatternId=="ground_shockwave"?"회피: 완전 회피+측면 약점 | 가드: 관통 피해 | 패링: 불가":
                "패링: 사슬 파괴+큰 브레이크 | 가드: 행동 봉쇄 | 회피: 동료 전이";
            GUI.Box(new Rect(500,115,920,245),$"BOSS INTENT — {p.DisplayName}\n대상: {battle.ReactionTarget?.DisplayName}   유형: {type}   타격: {p.HitCount}\n{guide}\n권장 근거: 가장 큰 보상과 다음 전투 연결을 만드는 대응",s);
        }
        void DrawReactionButton(Rect rect,ReactionType reaction,string label,GUIStyle style)
        {
            var p=battle.ActivePattern;PlayerReactionOptions option=reaction==ReactionType.Guard?PlayerReactionOptions.Guard:reaction==ReactionType.Dodge?PlayerReactionOptions.Dodge:PlayerReactionOptions.Parry;
            GUI.enabled=(p.AllowedReactions&option)!=0;if(GUI.Button(rect,GUI.enabled?label:$"{label}\n사용 불가",style))battle.ChooseReaction(reaction);GUI.enabled=true;
        }
        void DrawGauge(GUIStyle s)
        {
            const float x=500,y=590,w=920,h=55;var m=battle.GaugeLayout;
            GUI.Box(new Rect(430,525,1060,185),$"{battle.SelectedReaction} 방어 타이밍 — 공격 타이밍과 별도 입력",s);
            Zone(new Rect(x,y,w*m.SuccessStart,h),new Color(.22f,.24f,.28f),"EARLY",s);
            Zone(new Rect(x+w*m.SuccessStart,y,w*(m.SuccessEnd-m.SuccessStart),h),new Color(.1f,.58f,.7f),battle.Trauma.TimingPenaltyActive?"SUCCESS (-20%)":"SUCCESS",s);
            Zone(new Rect(x+w*m.SuccessEnd,y,w*(1-m.SuccessEnd),h),new Color(.28f,.22f,.25f),"LATE",s);
            var old=GUI.color;GUI.color=Color.red;GUI.Box(new Rect(x+w*m.Impact-4,y-8,8,h+16),"!");GUI.color=Color.cyan;GUI.Box(new Rect(x+w*battle.GaugeCursorNormalizedPosition-3,y-6,6,h+12),GUIContent.none);GUI.color=old;
            GUI.Label(new Rect(570,658,780,35),battle.InputNormalizedPosition.HasValue?"입력 완료":"한 번 탭하여 대응",s);
        }
        static void Zone(Rect r,Color c,string text,GUIStyle s){var old=GUI.color;GUI.color=c;GUI.Box(r,text,s);GUI.color=old;}
        void DrawResult(GUIStyle s)
        {
            var r=battle.LastReaction.Value;
            GUI.Box(new Rect(560,175,800,275),$"{battle.LastCombatRuleMessage}\n받은 피해 {r.ReceivedDamage} / 브레이크 {r.BreakDamage} / 카오스 +{battle.LastChaosEarned}\n{battle.Trauma.ResourceName} {battle.Trauma.Value}/100",s);
        }
    }
}
