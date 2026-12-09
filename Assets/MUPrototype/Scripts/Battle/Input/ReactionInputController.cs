using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MUPrototype.Battle.Input
{
    public sealed class ReactionInputController : MonoBehaviour
    {
        private InputAction reactionPress;
        private object activeOwner;
        private Action activeHandler;

        public bool HasActiveHandler => activeHandler != null;

        private void Awake()
        {
            reactionPress = new InputAction(
                "ReactionPress",
                InputActionType.Button);
            reactionPress.AddBinding("<Mouse>/leftButton");
            reactionPress.AddBinding("<Touchscreen>/primaryTouch/press");
            reactionPress.started += OnPressStarted;
        }

        private void OnEnable() => reactionPress?.Enable();
        private void OnDisable()
        {
            reactionPress?.Disable();
            Clear();
        }

        private void OnDestroy()
        {
            if (reactionPress == null)
                return;
            reactionPress.started -= OnPressStarted;
            reactionPress.Dispose();
        }

        private void OnPressStarted(InputAction.CallbackContext context)
        {
            DispatchPointerDown();
        }

        public void Bind(object owner, Action handler)
        {
            activeOwner = owner ?? throw new ArgumentNullException(nameof(owner));
            activeHandler =
                handler ?? throw new ArgumentNullException(nameof(handler));
        }

        public void Unbind(object owner)
        {
            if (!ReferenceEquals(activeOwner, owner))
                return;
            Clear();
        }

        public void Clear()
        {
            activeOwner = null;
            activeHandler = null;
        }

        public void DispatchPointerDown()
        {
            Action handler = activeHandler;
            handler?.Invoke();
        }
    }
}
