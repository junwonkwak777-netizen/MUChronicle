using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    public enum ReactionAssistLevel { Full,Standard,Minimal }
    public enum ReactionPresentationCue
    {
        ReactionReady,SuccessWindowApproach,SuccessWindowEnter,PerfectWindowEnter,
        PlayerInput,AttackReleased,AttackImpact,AttackRecovery,GuardImpact,
        DodgeSuccess,ParryImpact,PerfectParry,ReactionFail,ChaosGain
    }
    public interface IReactionFeedbackService
    {
        void PlayCue(ReactionPresentationCue cue);
        void RequestHaptic(ReactionPresentationCue cue);
        void RequestCameraShake(float strength);
        void RequestHitStop(float duration);
    }
    [CreateAssetMenu(fileName="ReactionPresentation",menuName="MU Prototype/Battle/Reaction Presentation")]
    public sealed class ReactionPresentationDefinition:ScriptableObject
    {
        [SerializeField] ReactionAssistLevel assistLevel=ReactionAssistLevel.Full;
        [SerializeField] bool showImpactLine=true,showSuccessZone=true,showPerfectZone=true,showTapPrompt=true;
        [Range(0f,1f)][SerializeField] float releaseNormalizedTime=.72f;
        [Min(0)][SerializeField] float successApproachLeadTime=.22f,gaugePulseDuration=.16f,
            inputMarkerDuration=1.5f,resultDisplayDuration=.9f,perfectResultDisplayDuration=1.1f;
        public ReactionAssistLevel AssistLevel=>assistLevel;
        public bool ShowImpactLine=>showImpactLine;
        public bool ShowSuccessZone=>showSuccessZone;
        public bool ShowPerfectZone=>showPerfectZone;
        public bool ShowTapPrompt=>showTapPrompt;
        public float ReleaseNormalizedTime=>releaseNormalizedTime;
        public float SuccessApproachLeadTime=>successApproachLeadTime;
        public float GaugePulseDuration=>gaugePulseDuration;
        public float InputMarkerDuration=>inputMarkerDuration;
        public float ResultDisplayDuration=>resultDisplayDuration;
        public float PerfectResultDisplayDuration=>perfectResultDisplayDuration;
    }
}
