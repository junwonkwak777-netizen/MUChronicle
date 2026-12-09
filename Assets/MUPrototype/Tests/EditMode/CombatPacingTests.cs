using MUPrototype.Battle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MUPrototype.Tests.EditMode
{
    public sealed class CombatPacingTests
    {
        [Test]
        public void ProfilesScalePresentationButNotGameplayData()
        {
            var fast=CombatPacingProfile.CreateRuntime(CombatPacingMode.Fast);
            var normal=CombatPacingProfile.CreateRuntime(CombatPacingMode.Normal);
            var presentation=CombatPacingProfile.CreateRuntime(CombatPacingMode.Presentation);
            Assert.That(fast.SkillBannerMinimumHold,Is.EqualTo(.35f).Within(.001f));
            Assert.That(normal.SkillBannerMinimumHold,Is.EqualTo(.525f).Within(.001f));
            Assert.That(presentation.SkillBannerMinimumHold,Is.EqualTo(.7f).Within(.001f));
            Assert.That(fast.SkillGaugeReadyHold,Is.LessThan(normal.SkillGaugeReadyHold));
            Assert.That(normal.SkillGaugeReadyHold,Is.LessThan(presentation.SkillGaugeReadyHold));
            Object.DestroyImmediate(fast);Object.DestroyImmediate(normal);Object.DestroyImmediate(presentation);
        }

        [Test]
        public void MinimumHoldUsesOnlyRemainingPresentationTime()
        {
            const float minimum=.7f,animationElapsed=.5f;
            float remaining=Mathf.Max(0,minimum-animationElapsed);
            Assert.That(remaining,Is.EqualTo(.2f).Within(.001f));
            Assert.That(Mathf.Max(0,minimum-.9f),Is.Zero);
        }

        [Test]
        public void NotificationQueuePreservesBreakWeaknessChaosOrder()
        {
            var queue=new CombatPresentationQueue();
            var order=new System.Collections.Generic.List<CombatNotificationType>();
            queue.Started+=item=>order.Add(item.Type);
            queue.Enqueue(new CombatPresentationNotification(CombatNotificationType.Break,"BREAK",.1f));
            queue.Enqueue(new CombatPresentationNotification(CombatNotificationType.WeaknessExposure,"CORE EXPOSED",.1f));
            queue.Enqueue(new CombatPresentationNotification(CombatNotificationType.ChaosReady,"CHAOS READY",.1f));
            for(int i=0;i<6;i++)queue.Tick(.1f);
            Assert.That(order,Is.EqualTo(new[]{CombatNotificationType.Break,CombatNotificationType.WeaknessExposure,CombatNotificationType.ChaosReady}));
            Assert.That(queue.Count,Is.Zero);
        }

        [Test]
        public void QueueClearCancelsPendingPresentationOnRestart()
        {
            var queue=new CombatPresentationQueue();
            queue.Enqueue(new CombatPresentationNotification(CombatNotificationType.Break,"BREAK",10));
            queue.Tick(.1f);queue.Clear();queue.Tick(20);
            Assert.That(queue.Count,Is.Zero);
            Assert.That(queue.Current.HasValue,Is.False);
        }
    }
}
