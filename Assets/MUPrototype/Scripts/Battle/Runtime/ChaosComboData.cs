using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    [CreateAssetMenu(fileName = "ChaosCombo", menuName = "MU Prototype/Battle/Chaos Combo")]
    public sealed class ChaosComboData : ScriptableObject
    {
        public string comboId = "chaos_union";
        public string displayName = "카오스 연계기";
        [Min(0.1f)] public float damageCoefficient = 2.5f;
        [Min(0f)] public float breakCoefficient = 1f;
        [Min(.2f)] public float animationDuration = 1.35f;
        [Range(0f, 1f)] public float impactNormalizedTime = .62f;
        [Range(0f, .5f)] public float participantStartInterval = .14f;
        public AnimationClip[] characterComboClips;
        public GameObject comboVfxPrefab;
        public AudioClip startAudio;
        public AudioClip impactAudio;
        public bool consumeGaugeOnStart = true;
        public bool allowAutoUse;
    }
}
