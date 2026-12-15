// The wand: an XRGrabInteractable with a tip transform.
// - First grab completes the "Pick up the wand" station.
// - Trigger pressed / released while held -> TriggerDown / TriggerUp events (used to draw spells).
// - The tip glows while held (optional light / particles).
using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using WizardsApprentice.Core;

namespace WizardsApprentice.WandSystem
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Wand : MonoBehaviour
    {
        [Tooltip("Empty child object at the end of the wand")]
        public Transform tip;
        [Tooltip("Optional effects enabled while the wand is held")]
        public GameObject heldGlow;
        public ParticleSystem tipSparkles;

        public bool IsHeld { get; private set; }
        public bool IsTriggerPressed { get; private set; }
        public IXRInteractor Holder { get; private set; }

        public event Action TriggerDown;
        public event Action TriggerUp;

        XRGrabInteractable _grab;

        void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            if (tip == null) tip = transform;
            if (heldGlow) heldGlow.SetActive(false);
        }

        void OnEnable()
        {
            _grab.selectEntered.AddListener(OnGrabbed);
            _grab.selectExited.AddListener(OnReleased);
            _grab.activated.AddListener(OnActivated);
            _grab.deactivated.AddListener(OnDeactivated);
        }

        void OnDisable()
        {
            _grab.selectEntered.RemoveListener(OnGrabbed);
            _grab.selectExited.RemoveListener(OnReleased);
            _grab.activated.RemoveListener(OnActivated);
            _grab.deactivated.RemoveListener(OnDeactivated);
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            IsHeld = true;
            Holder = args.interactorObject;
            if (heldGlow) heldGlow.SetActive(true);
            Haptics.Pulse(Holder, 0.6f, 0.15f);

            var lesson = LessonManager.Instance;
            if (lesson != null && lesson.IsActive(Station.PickWand))
                lesson.Complete(Station.PickWand);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            IsHeld = false;
            Holder = null;
            if (heldGlow) heldGlow.SetActive(false);
            if (IsTriggerPressed) OnDeactivated(null);
        }

        void OnActivated(ActivateEventArgs args)
        {
            IsTriggerPressed = true;
            if (tipSparkles) tipSparkles.Play();
            TriggerDown?.Invoke();
        }

        void OnDeactivated(DeactivateEventArgs args)
        {
            IsTriggerPressed = false;
            if (tipSparkles) tipSparkles.Stop();
            TriggerUp?.Invoke();
        }

        public void Pulse(float amplitude = 0.4f, float duration = 0.08f) => Haptics.Pulse(Holder, amplitude, duration);
    }
}
