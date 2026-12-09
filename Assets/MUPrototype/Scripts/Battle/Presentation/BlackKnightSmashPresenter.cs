using MUPrototype.Battle.Core;
using MUPrototype.Battle.Runtime;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    [RequireComponent(typeof(BlackKnightSmashController))]
    public sealed class BlackKnightSmashPresenter : MonoBehaviour
    {
        private BlackKnightSmashController controller;
        private ReactionBattleController battleController;
        private BattleSession subscribedSession;
        private BattlePhase phase;
        private SmashImpactResult? visibleResult;
        private float clearResultAt;

        public bool IsSmashButtonVisible => phase == BattlePhase.PlayerCommand;
        public bool IsAttackTimingGaugeVisible => false;

        private void Awake()
        {
            controller = GetComponent<BlackKnightSmashController>();
            battleController = GetComponent<ReactionBattleController>();
        }

        private void OnEnable()
        {
            controller.SmashImpacted += OnSmashImpacted;
        }

        private void Start()
        {
            battleController.SessionCreated += OnSessionCreated;
            OnSessionCreated(battleController.Session);
        }

        private void OnDisable()
        {
            controller.SmashImpacted -= OnSmashImpacted;
            battleController.SessionCreated -= OnSessionCreated;
            if (subscribedSession != null)
                subscribedSession.BattleStateChanged -= OnBattleStateChanged;
        }

        private void OnSmashImpacted(SmashImpactResult result)
        {
            visibleResult = result;
            clearResultAt = Time.unscaledTime + 0.8f;
        }

        private void OnSessionCreated(BattleSession session)
        {
            if (subscribedSession != null)
                subscribedSession.BattleStateChanged -= OnBattleStateChanged;
            subscribedSession = session;
            phase = session.Phase;
            session.BattleStateChanged += OnBattleStateChanged;
        }

        private void OnBattleStateChanged(BattlePhase previous, BattlePhase next)
        {
            phase = next;
        }

        private void OnGUI()
        {
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(
                Screen.width / 1920f,
                Screen.height / 1080f,
                1f));

            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold
            };
            GUIStyle resultStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 32,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };

            if (IsSmashButtonVisible &&
                GUI.Button(
                    new Rect(50, 430, 420, 120),
                    "BLACK KNIGHT SMASH",
                    buttonStyle))
                controller.SelectSmash();

            if (phase == BattlePhase.PlayerActionImpact &&
                visibleResult.HasValue &&
                Time.unscaledTime < clearResultAt)
            {
                SmashImpactResult result = visibleResult.Value;
                GUI.Box(
                    new Rect(510, 430, 620, 130),
                    $"BLACK KNIGHT SMASH\nDamage {result.Damage}\n" +
                    $"Break Damage {result.BreakDamage}",
                    resultStyle);
            }
            else
            {
                visibleResult = null;
            }

            GUI.matrix = previousMatrix;
        }
    }
}
