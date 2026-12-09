using System;
using MUPrototype.Battle.Core;
using UnityEngine;

namespace MUPrototype.Battle.Runtime
{
    [RequireComponent(typeof(ReactionBattleController))]
    public sealed class BlackKnightSmashController : MonoBehaviour
    {
        [SerializeField] private float windupDuration = 0.25f;

        private ReactionBattleController battle;
        private float windupElapsed;
        private bool impactApplied;

        public event Action<SmashImpactResult> SmashImpacted;
        public SmashSkillSettings Settings { get; private set; }
        public BattleSession BattleSession => battle?.Session;
        public bool UsesAttackTimingInput => false;

        private void Awake()
        {
            battle = GetComponent<ReactionBattleController>();
            Settings = SmashSkillSettings.Default;
        }

        private void Start()
        {
            battle.SessionCreated += OnSessionCreated;
        }

        private void OnDisable()
        {
            if (battle != null)
                battle.SessionCreated -= OnSessionCreated;
        }

        private void Update()
        {
            if (battle.Session?.Phase != BattlePhase.PlayerActionWindup ||
                impactApplied)
                return;

            windupElapsed += Time.unscaledDeltaTime;
            if (windupElapsed >= windupDuration)
                ApplyImpactOnce();
        }

        public void SelectSmash()
        {
            if (battle.Session.Phase != BattlePhase.PlayerCommand)
                return;
            windupElapsed = 0f;
            impactApplied = false;
            battle.Session.BeginPlayerAction();
        }

        public void ApplyImpactOnce()
        {
            if (impactApplied ||
                battle.Session.Phase != BattlePhase.PlayerActionWindup)
                return;
            impactApplied = true;
            battle.Session.ResolvePlayerAction(
                Settings.BaseDamage,
                Settings.BreakDamage);
            var result = new SmashImpactResult(
                Settings.BaseDamage,
                Settings.BreakDamage);
            SmashImpacted?.Invoke(result);
            Debug.Log(
                $"BLACK KNIGHT SMASH: Damage {result.Damage}, " +
                $"Break Damage {result.BreakDamage}");
        }

        private void OnSessionCreated(BattleSession session)
        {
            windupElapsed = 0f;
            impactApplied = false;
        }
    }
}
