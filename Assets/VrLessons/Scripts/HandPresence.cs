using UnityEngine;
using UnityEngine.InputSystem;

namespace VrLessons
{
    public sealed class HandPresence : MonoBehaviour
    {
        private static readonly int GripParameter = Animator.StringToHash("Grip");
        private static readonly int TriggerParameter = Animator.StringToHash("Trigger");

        [SerializeField] private Animator animator;
        [SerializeField] private GameObject model;
        [SerializeField] private InputAction grip;
        [SerializeField] private InputAction trigger;
        [SerializeField] private InputAction isTracked;

        public void Configure(Animator handAnimator, string devicePath)
        {
            animator = handAnimator;
            model = handAnimator.gameObject;
            grip = new InputAction("Grip", InputActionType.Value, devicePath + "/grip",
                expectedControlType: "Axis");
            trigger = new InputAction("Trigger", InputActionType.Value, devicePath + "/trigger",
                expectedControlType: "Axis");
            isTracked = new InputAction("Is Tracked", InputActionType.Button, devicePath + "/isTracked",
                expectedControlType: "Button");
        }

        private void OnEnable()
        {
            grip.Enable();
            trigger.Enable();
            isTracked.Enable();
        }

        private void OnDisable()
        {
            grip.Disable();
            trigger.Disable();
            isTracked.Disable();
        }

        private void OnDestroy()
        {
            grip.Dispose();
            trigger.Dispose();
            isTracked.Dispose();
        }

        private void Update()
        {
            bool visible = isTracked.IsPressed();
            if (model.activeSelf != visible)
                model.SetActive(visible);

            if (!visible)
                return;

            animator.SetFloat(GripParameter, Mathf.Clamp01(grip.ReadValue<float>()));
            animator.SetFloat(TriggerParameter, Mathf.Clamp01(trigger.ReadValue<float>()));
        }
    }
}
