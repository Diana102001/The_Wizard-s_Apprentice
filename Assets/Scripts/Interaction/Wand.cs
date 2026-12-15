using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using WizardsApprentice.Lesson;

namespace WizardsApprentice.Interaction
{
    /// <summary>
    /// The wand. Needs an XRGrabInteractable (usable in either hand) on the same object.
    /// On grab: glow + haptic pulse + completes the "Pick up the wand" step.
    /// Exposes the tip and the holding hand for the levitation and spell stations.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Wand : MonoBehaviour
    {
        [Tooltip("Empty child at the end of the wand. Used for the trail and the gesture recording.")]
        [SerializeField] Transform tip;
        [Tooltip("Renderer of the wand whose material gets an emission glow when held.")]
        [SerializeField] Renderer glowRenderer;
        [SerializeField] Color glowColor = new Color(0.4f, 0.8f, 1f);
        [SerializeField] float glowIntensity = 2f;
        [SerializeField, Range(0f, 1f)] float hapticAmplitude = 0.5f;
        [SerializeField] float hapticDuration = 0.15f;
        [SerializeField] AudioSource pickUpSound;

        public Transform Tip => tip != null ? tip : transform;
        public bool IsHeld => grab.isSelected;
        /// <summary>The controller holding the wand (null if not held). Use it for haptics in other stations.</summary>
        public XRBaseInputInteractor HoldingInteractor { get; private set; }

        XRGrabInteractable grab;
        Material glowMaterial;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            if (glowRenderer != null)
            {
                glowMaterial = glowRenderer.material; // instance, so only this wand glows
                glowMaterial.EnableKeyword("_EMISSION");
                SetGlow(false);
            }
        }

        void Update()
        {
            // After a restart the user may still hold the wand: count it as picked up.
            var lesson = LessonManager.Instance;
            if (grab.isSelected && lesson != null && lesson.CurrentStep == LessonStep.PickUpWand)
                lesson.CompleteStep(LessonStep.PickUpWand);
        }

        void OnEnable()
        {
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            HoldingInteractor = args.interactorObject as XRBaseInputInteractor;
            SetGlow(true);
            Pulse(hapticAmplitude, hapticDuration);
            if (pickUpSound != null) pickUpSound.Play();

            if (LessonManager.Instance != null)
                LessonManager.Instance.CompleteStep(LessonStep.PickUpWand);
        }

        void OnReleased(SelectExitEventArgs args)
        {
            HoldingInteractor = null;
            SetGlow(false);
        }

        /// <summary>Haptic pulse on the hand holding the wand. Call it from any station for feedback.</summary>
        public void Pulse(float amplitude, float duration)
        {
            if (HoldingInteractor != null) HoldingInteractor.SendHapticImpulse(amplitude, duration);
        }

        void SetGlow(bool on)
        {
            if (glowMaterial == null) return;
            glowMaterial.SetColor(EmissionColor, on ? glowColor * glowIntensity : Color.black);
        }
    }
}
