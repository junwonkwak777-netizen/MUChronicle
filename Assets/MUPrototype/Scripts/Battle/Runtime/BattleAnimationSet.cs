using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    [CreateAssetMenu(fileName="BattleAnimationSet",menuName="MU Prototype/Battle/Animation Set")]
    public sealed class BattleAnimationSet : ScriptableObject
    {
        public RuntimeAnimatorController baseController;public Avatar avatar;
        public AnimationClip idleClip,skill01Clip,skill02Clip,guardClip,evadeClip,parryClip,hitClip,deathClip,victoryClip;
        [Range(0,1)]public float skill01ImpactNormalizedTime=.45f,skill02ImpactNormalizedTime=.52f,guardImpactNormalizedTime=.5f,evadeImpactNormalizedTime=.5f,parryImpactNormalizedTime=.5f;
        public bool useRootMotion;[Range(0,.3f)]public float defaultCrossFadeDuration=.1f;
    }
}
