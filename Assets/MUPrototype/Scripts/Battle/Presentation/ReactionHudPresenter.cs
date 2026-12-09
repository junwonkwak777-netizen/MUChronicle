using MUPrototype.Battle.Core;
using MUPrototype.Battle.Runtime;
using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    [RequireComponent(typeof(ReactionBattleController))]
    public sealed class ReactionHudPresenter : MonoBehaviour
    {
        private ReactionBattleController controller;
        private BattleSession subscribedSession;
        private BattlePhase phase;

        public bool IsReactionGaugeVisible =>
            phase == BattlePhase.EnemyAttackWindup ||
            phase == BattlePhase.ReactionTiming;
        public bool AreReactionButtonsVisible =>
            phase == BattlePhase.ReactionChoice;
        public bool IsReactionInputAreaVisible =>
            phase == BattlePhase.ReactionTiming;
        public bool IsAnnouncementVisible =>
            phase == BattlePhase.EnemyAttackAnnouncement;
        public bool IsChoiceConfirmationVisible =>
            phase == BattlePhase.ReactionChoiceConfirmed;
        public bool IsTapNowVisible => IsReactionInputAreaVisible;

        private void Awake() => controller = GetComponent<ReactionBattleController>();

        private void Start()
        {
            controller.SessionCreated += OnSessionCreated;
            OnSessionCreated(controller.Session);
        }

        private void OnDisable()
        {
            controller.SessionCreated -= OnSessionCreated;
            if (subscribedSession != null)
                subscribedSession.BattleStateChanged -= OnBattleStateChanged;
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
            if (controller.Session == null)
                return;

            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(
                Screen.width / 1920f,
                Screen.height / 1080f,
                1f));

            BattleSession session = controller.Session;
            GUIStyle panelStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 25,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(24, 24, 14, 14)
            };
            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 34,
                fontStyle = FontStyle.Bold
            };

            if (IsAnnouncementVisible)
            {
                GUI.Box(new Rect(560, 90, 800, 190),
                    $"BOSS ATTACK\n{session.TelegraphPatternName.ToUpperInvariant()}",
                    panelStyle);
            }

            if (AreReactionButtonsVisible)
            {
                GUI.Box(new Rect(500, 100, 920, 130),
                    "방어 방법을 선택하세요", panelStyle);
                if (GUI.Button(new Rect(260, 300, 420, 160),
                    "GUARD\n피해 감소 / 넓은 판정", buttonStyle))
                    controller.ChooseReaction(ReactionType.Guard);
                if (GUI.Button(new Rect(750, 300, 420, 160),
                    "DODGE\n피해 무효 / 중간 판정", buttonStyle))
                    controller.ChooseReaction(ReactionType.Dodge);
                if (GUI.Button(new Rect(1240, 300, 420, 160),
                    "PARRY\n피해 무효 및 반격 / 좁은 판정", buttonStyle))
                    controller.ChooseReaction(ReactionType.Parry);
            }

            if (IsChoiceConfirmationVisible)
                GUI.Box(new Rect(610, 250, 700, 180),
                    $"{session.SelectedReaction?.ToString().ToUpperInvariant()} READY",
                    panelStyle);

            if (IsReactionGaugeVisible)
                DrawReactionGauge(session);

            if (IsReactionInputAreaVisible)
                GUI.Box(new Rect(300, 780, 1320, 190),
                    session.HasReactionInput
                        ? "INPUT RECORDED"
                        : "TAP ONCE — REACTION TIMING",
                    buttonStyle);

            if (phase == BattlePhase.Victory ||
                phase == BattlePhase.Defeat)
            {
                if (GUI.Button(
                    new Rect(750, 800, 420, 140),
                    "RESTART",
                    buttonStyle))
                    controller.RestartBattle();
            }

            DrawDebugPanel(session, panelStyle);

            GUI.matrix = previousMatrix;
        }

        private void DrawReactionGauge(BattleSession session)
        {
            EnemyAttackPattern pattern = session.ActiveEnemyPattern;
            const float x = 550f;
            const float y = 260f;
            const float width = 1320f;
            const float height = 260f;
            float duration = Mathf.Max(0.01f, pattern.WindupDuration);

            GUI.Box(new Rect(x, y, width, height),
                $"REACTION TIMING — {pattern.DisplayName}");

            DrawSelectedWindows(pattern, session.SelectedReaction,
                new Rect(x, y + 85, width, 70),
                new Rect(x, y + 165, width, 48));

            float impactX = x + width * Mathf.Clamp01(
                pattern.ImpactTime / duration);
            DrawMarker(new Rect(impactX - 3, y + 40, 6, 195), Color.red);

            float cursorTime = session.ReactionInputTime ??
                controller.EnemyTimelineElapsed;
            float cursorX = x + width * Mathf.Clamp01(cursorTime / duration);
            DrawMarker(new Rect(cursorX - 4, y + 35, 8, 205),
                session.HasReactionInput ? Color.white : Color.yellow);

            GUI.Label(new Rect(50, 530, 1200, 55),
                $"Impact in {controller.ImpactRemaining:+0.000;-0.000;0.000}s" +
                $"    Selected: {session.SelectedReaction?.ToString() ?? "None"}" +
                $"    Offset: {FormatOffset(session.ReactionInputOffset)}");
        }

        private static void DrawSelectedWindows(
            EnemyAttackPattern pattern,
            ReactionType? selected,
            Rect successRow,
            Rect perfectRow)
        {
            if (!selected.HasValue)
                return;
            switch (selected.Value)
            {
                case ReactionType.Guard:
                    DrawWindow(pattern.GuardWindowStart, pattern.GuardWindowEnd,
                        pattern, successRow, new Color(0.2f, 0.65f, 1f, 0.8f),
                        "GUARD SUCCESS");
                    DrawWindow(pattern.PerfectGuardWindowStart,
                        pattern.PerfectGuardWindowEnd, pattern, perfectRow,
                        new Color(0.2f, 0.95f, 1f, 0.95f), "PERFECT");
                    break;
                case ReactionType.Dodge:
                    DrawWindow(pattern.DodgeWindowStart, pattern.DodgeWindowEnd,
                        pattern, successRow, new Color(0.2f, 1f, 0.45f, 0.8f),
                        "DODGE SUCCESS");
                    DrawWindow(pattern.PerfectDodgeWindowStart,
                        pattern.PerfectDodgeWindowEnd, pattern, perfectRow,
                        new Color(0.8f, 1f, 0.2f, 0.95f), "PERFECT");
                    break;
                case ReactionType.Parry:
                    DrawWindow(pattern.ParryWindowStart, pattern.ParryWindowEnd,
                        pattern, successRow, new Color(1f, 0.65f, 0.1f, 0.85f),
                        "PARRY SUCCESS");
                    DrawWindow(pattern.PerfectParryWindowStart,
                        pattern.PerfectParryWindowEnd, pattern, perfectRow,
                        new Color(1f, 0.2f, 0.8f, 0.95f), "PERFECT");
                    break;
            }
        }

        private static void DrawWindow(
            float start,
            float end,
            EnemyAttackPattern pattern,
            Rect row,
            Color color,
            string label)
        {
            float duration = Mathf.Max(0.01f, pattern.WindupDuration);
            float startTime = pattern.ImpactTime + start;
            float endTime = pattern.ImpactTime + end;
            Rect rect = new Rect(
                row.x + row.width * Mathf.Clamp01(startTime / duration),
                row.y,
                row.width * Mathf.Clamp01((endTime - startTime) / duration),
                row.height);
            Color previous = GUI.color;
            GUI.color = color;
            GUI.Box(rect, label);
            GUI.color = previous;
        }

        private static void DrawMarker(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.Box(rect, GUIContent.none);
            GUI.color = previous;
        }

        private void DrawDebugPanel(BattleSession session, GUIStyle style)
        {
            ReactionOutcome? outcome = session.LastReactionOutcome;
            GUI.Box(new Rect(20, 20, 500, 360),
                $"Phase: {phase}\n" +
                $"Pattern: {session.TelegraphPatternName}\n" +
                $"Selected: {session.SelectedReaction?.ToString() ?? "None"}\n" +
                $"Announcement Remaining: {controller.AnnouncementRemaining:0.00}\n" +
                $"Choice: {(phase == BattlePhase.ReactionChoice ? "Waiting" : "Inactive")}\n" +
                $"Windup Elapsed: {controller.EnemyTimelineElapsed:0.000}\n" +
                $"Impact Remaining: {controller.ImpactRemaining:0.000}\n" +
                $"Gauge Position: {controller.GaugeNormalizedPosition:0.000}\n" +
                $"Input Recorded: {session.HasReactionInput}\n" +
                $"Input Offset: {FormatOffset(session.ReactionInputOffset)}\n" +
                $"Result: {FormatResult(outcome)}\n" +
                $"Damage Taken: {outcome?.ReceivedDamage ?? 0}\n" +
                $"Break Damage: {outcome?.BreakDamage ?? 0}\n" +
                $"Counter Damage: {outcome?.CounterDamage ?? 0}",
                style);
        }

        private static string FormatOffset(float? value)
        {
            return value.HasValue ? value.Value.ToString("+0.000;-0.000;0.000") : "No Input";
        }

        private static string FormatResult(ReactionOutcome? outcome)
        {
            if (!outcome.HasValue)
                return "Pending";
            if (outcome.Value.Timing == TimingResult.NoInput)
                return "No Input";
            if (outcome.Value.Timing == TimingResult.Perfect)
                return $"Perfect {outcome.Value.ResolvedReaction}";
            return $"{outcome.Value.Timing} {outcome.Value.ResolvedReaction}";
        }
    }
}
