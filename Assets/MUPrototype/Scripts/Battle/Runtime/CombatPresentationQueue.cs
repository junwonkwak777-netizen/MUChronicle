using System;
using System.Collections.Generic;

namespace MUPrototype.Battle.Runtime
{
    public enum CombatNotificationType { Break, WeaknessExposure, ChaosReady, TeamSkillReady }

    public readonly struct CombatPresentationNotification
    {
        public readonly CombatNotificationType Type;
        public readonly string Message;
        public readonly float MinimumHold;
        public CombatPresentationNotification(CombatNotificationType type, string message, float minimumHold)
        {
            Type = type; Message = message; MinimumHold = Math.Max(0, minimumHold);
        }
    }

    public sealed class CombatPresentationQueue
    {
        readonly Queue<CombatPresentationNotification> pending = new Queue<CombatPresentationNotification>();
        float elapsed;
        public CombatPresentationNotification? Current { get; private set; }
        public int Count => pending.Count + (Current.HasValue ? 1 : 0);
        public event Action<CombatPresentationNotification> Started;
        public event Action<CombatPresentationNotification> Completed;

        public void Enqueue(CombatPresentationNotification item) => pending.Enqueue(item);
        public void Clear() { pending.Clear(); Current = null; elapsed = 0; }
        public void Tick(float deltaTime)
        {
            if (!Current.HasValue)
            {
                if (pending.Count == 0) return;
                Current = pending.Dequeue(); elapsed = 0; Started?.Invoke(Current.Value);
            }
            elapsed += Math.Max(0, deltaTime);
            if (elapsed < Current.Value.MinimumHold) return;
            var completed = Current.Value; Current = null; elapsed = 0; Completed?.Invoke(completed);
        }
    }
}
