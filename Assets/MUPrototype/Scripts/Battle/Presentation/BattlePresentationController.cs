using System.Collections;
using MUPrototype.Battle.Core;
using MUPrototype.Battle.Runtime;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    [RequireComponent(typeof(ReactionBattleController))]
    public sealed class BattlePresentationController : MonoBehaviour
    {
        private ReactionBattleController battleController;
        private Transform player;
        private Transform enemy;
        private Transform battleCamera;
        private Vector3 playerOrigin;
        private Vector3 enemyOrigin;
        private Vector3 cameraOrigin;
        private Coroutine feedbackRoutine;
        private string feedbackText = string.Empty;
        private Color feedbackColor = Color.clear;
        private bool subscribed;
        private BattlePhase phase;

        public bool IsFeedbackRunning => feedbackRoutine != null;

        private IEnumerator Start()
        {
            battleController = GetComponent<ReactionBattleController>();
            player = GameObject.Find("PlayerDummy")?.transform;
            enemy = GameObject.Find("EnemyDummy")?.transform;
            battleCamera = Camera.main?.transform;
            if (player != null) playerOrigin = player.position;
            if (enemy != null) enemyOrigin = enemy.position;
            if (battleCamera != null) cameraOrigin = battleCamera.position;

            while (battleController.Session == null)
                yield return null;

            battleController.Session.ReactionResult += OnReactionResult;
            battleController.Session.BattleStateChanged += OnBattleStateChanged;
            phase = battleController.Session.Phase;
            battleController.SessionCreated += OnSessionCreated;
            subscribed = true;
        }

        private void OnDisable()
        {
            if (subscribed && battleController?.Session != null)
                battleController.Session.ReactionResult -= OnReactionResult;
            if (subscribed && battleController?.Session != null)
                battleController.Session.BattleStateChanged -= OnBattleStateChanged;
            if (battleController != null)
                battleController.SessionCreated -= OnSessionCreated;
            subscribed = false;
            ResetPresentationState();
        }

        private void OnReactionResult(ReactionOutcome outcome)
        {
            ResetPresentationState();
            feedbackRoutine = StartCoroutine(PlayFeedback(outcome));
        }

        private void OnSessionCreated(BattleSession session)
        {
            ResetPresentationState();
            session.ReactionResult += OnReactionResult;
            session.BattleStateChanged += OnBattleStateChanged;
            phase = session.Phase;
        }

        private void OnBattleStateChanged(BattlePhase previous, BattlePhase next)
        {
            phase = next;
            if (next == BattlePhase.EnemyAttackWindup && enemy != null)
                enemy.position = enemyOrigin + Vector3.back * 0.35f;
            if (next == BattlePhase.EnemyImpact && enemy != null)
                enemy.position = Vector3.Lerp(
                    enemyOrigin, playerOrigin, 0.55f);
        }

        private void Update()
        {
            if (enemy == null || battleController?.Session == null)
                return;
            if (phase == BattlePhase.ReactionTiming)
            {
                float progress = battleController.GaugeNormalizedPosition;
                Vector3 raised = enemyOrigin +
                    Vector3.up * Mathf.Sin(progress * Mathf.PI) * 0.65f;
                Vector3 target = progress < 0.75f
                    ? raised + Vector3.back * 0.35f
                    : Vector3.Lerp(
                        raised,
                        Vector3.Lerp(enemyOrigin, playerOrigin, 0.55f),
                        (progress - 0.75f) / 0.25f);
                enemy.position = target;
            }
            else if (phase == BattlePhase.EnemyRecovery)
            {
                enemy.position = Vector3.Lerp(
                    enemy.position,
                    enemyOrigin,
                    Mathf.Clamp01(Time.unscaledDeltaTime * 6f));
            }
        }

        private IEnumerator PlayFeedback(ReactionOutcome outcome)
        {
            if (outcome.Timing == TimingResult.Miss ||
                outcome.Timing == TimingResult.NoInput)
            {
                yield return ShowOverlay("HIT!", Color.red, 0.8f);
            }
            else if (outcome.ResolvedReaction == ReactionType.Guard)
            {
                yield return ShowOverlay("SHIELD", Color.cyan, 0.8f);
            }
            else if (outcome.ResolvedReaction == ReactionType.Dodge)
            {
                feedbackText = "DODGE";
                feedbackColor = Color.cyan;
                yield return MovePlayerLeftAndReturn();
                yield return new WaitForSecondsRealtime(0.5f);
            }
            else if (outcome.ResolvedReaction == ReactionType.Parry &&
                     outcome.Timing == TimingResult.Perfect)
            {
                yield return PerfectParryFeedback();
            }
            else
            {
                yield return ShowOverlay("CLASH!", Color.yellow, 0.8f);
            }

            feedbackText = string.Empty;
            feedbackColor = Color.clear;
            feedbackRoutine = null;
        }

        private IEnumerator ShowOverlay(string text, Color color, float duration)
        {
            feedbackText = text;
            feedbackColor = color;
            yield return new WaitForSecondsRealtime(duration);
        }

        private IEnumerator MovePlayerLeftAndReturn()
        {
            if (player == null)
                yield break;

            float duration = 0.15f;
            float elapsed = 0f;
            Vector3 left = playerOrigin + Vector3.left * 1.5f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                player.position = Vector3.Lerp(
                    playerOrigin, left, elapsed / duration);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                player.position = Vector3.Lerp(
                    left, playerOrigin, elapsed / duration);
                yield return null;
            }
            player.position = playerOrigin;
        }

        private IEnumerator PerfectParryFeedback()
        {
            feedbackText = "PERFECT PARRY! COUNTER";
            feedbackColor = Color.yellow;
            Time.timeScale = 0f;

            float duration = 0.1f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (battleCamera != null)
                {
                    battleCamera.position =
                        cameraOrigin + Random.insideUnitSphere * 0.08f;
                }
                yield return null;
            }

            Time.timeScale = 1f;
            if (battleCamera != null) battleCamera.position = cameraOrigin;
            yield return new WaitForSecondsRealtime(0.7f);
        }

        private void ResetPresentationState()
        {
            if (feedbackRoutine != null)
                StopCoroutine(feedbackRoutine);
            feedbackRoutine = null;
            Time.timeScale = 1f;
            if (player != null) player.position = playerOrigin;
            if (enemy != null) enemy.position = enemyOrigin;
            if (battleCamera != null) battleCamera.position = cameraOrigin;
            feedbackText = string.Empty;
            feedbackColor = Color.clear;
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(feedbackText))
                return;

            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(
                Screen.width / 1920f,
                Screen.height / 1080f,
                1f));
            Color previous = GUI.color;
            GUI.color = feedbackColor;
            GUIStyle feedbackStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 52,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.Box(
                new Rect(560, 90, 800, 150),
                feedbackText,
                feedbackStyle);
            GUI.color = previous;
            GUI.matrix = previousMatrix;
        }
    }
}
