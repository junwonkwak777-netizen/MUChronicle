using System.Collections;
using MUPrototype.Battle.Input;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MUPrototype.Tests.PlayMode
{
    public sealed class ReactionInputPlayModeTests
    {
        [UnityTest]
        public IEnumerator PointerDown_IsDeliveredOnlyToCurrentOwner()
        {
            var gameObject = new GameObject("ReactionInputTest");
            var input = gameObject.AddComponent<ReactionInputController>();
            object attackOwner = new object();
            object defenseOwner = new object();
            int attackCount = 0;
            int defenseCount = 0;
            yield return null;

            input.Bind(attackOwner, () => attackCount++);
            input.Bind(defenseOwner, () => defenseCount++);
            input.DispatchPointerDown();

            Assert.That(attackCount, Is.Zero);
            Assert.That(defenseCount, Is.EqualTo(1));

            input.Unbind(attackOwner);
            input.DispatchPointerDown();
            Assert.That(defenseCount, Is.EqualTo(2));

            Object.Destroy(gameObject);
        }

        [UnityTest]
        public IEnumerator Unbind_RemovesPreviousStateHandler()
        {
            var gameObject = new GameObject("ReactionInputTest");
            var input = gameObject.AddComponent<ReactionInputController>();
            object owner = new object();
            int count = 0;
            yield return null;

            input.Bind(owner, () => count++);
            input.Unbind(owner);
            input.DispatchPointerDown();

            Assert.That(count, Is.Zero);
            Assert.That(input.HasActiveHandler, Is.False);
            Object.Destroy(gameObject);
        }
    }
}
