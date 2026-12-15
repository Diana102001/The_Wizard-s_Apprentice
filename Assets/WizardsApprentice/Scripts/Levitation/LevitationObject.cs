// Put on the object to levitate (e.g. a feather), together with XRGrabInteractable + Rigidbody.
// In XRGrabInteractable set "Far Attach Mode" = Far so the object floats at the end of the ray
// instead of jumping into the hand: this is the "levitation" interaction.
// Glows / sparkles while hovered or held. Returns to its start if it falls on the floor.
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using WizardsApprentice.Core;

namespace WizardsApprentice.Levitation
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public class LevitationObject : MonoBehaviour
    {
        public GameObject hoverGlow;
        public ParticleSystem levitateSparkles;
        [Tooltip("If the object drops below this height (world Y), it is put back at its start")]
        public float resetBelowY = 0.05f;

        XRGrabInteractable _grab;
        Rigidbody _rb;
        Vector3 _startPos;
        Quaternion _startRot;

        void Awake()
        {
            _grab = GetComponent<XRGrabInteractable>();
            _rb = GetComponent<Rigidbody>();
            _startPos = transform.position;
            _startRot = transform.rotation;
            if (hoverGlow) hoverGlow.SetActive(false);
        }

        void OnEnable()
        {
            _grab.hoverEntered.AddListener(OnHoverIn);
            _grab.hoverExited.AddListener(OnHoverOut);
            _grab.selectEntered.AddListener(OnSelectIn);
            _grab.selectExited.AddListener(OnSelectOut);
        }

        void OnDisable()
        {
            _grab.hoverEntered.RemoveListener(OnHoverIn);
            _grab.hoverExited.RemoveListener(OnHoverOut);
            _grab.selectEntered.RemoveListener(OnSelectIn);
            _grab.selectExited.RemoveListener(OnSelectOut);
        }

        void OnHoverIn(HoverEnterEventArgs a) { if (hoverGlow) hoverGlow.SetActive(true); }
        void OnHoverOut(HoverExitEventArgs a) { if (hoverGlow && !_grab.isSelected) hoverGlow.SetActive(false); }

        void OnSelectIn(SelectEnterEventArgs a)
        {
            // Being placed in a socket is also a "select": only count real hands/rays.
            if (a.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor) return;
            if (levitateSparkles) levitateSparkles.Play();
            Haptics.Pulse(a.interactorObject, 0.3f, 0.1f);
        }

        void OnSelectOut(SelectExitEventArgs a)
        {
            if (levitateSparkles) levitateSparkles.Stop();
            if (hoverGlow) hoverGlow.SetActive(false);
        }

        void Update()
        {
            if (!_grab.isSelected && transform.position.y < resetBelowY)
            {
                var lesson = LessonManager.Instance;
                if (lesson != null && lesson.IsActive(Station.Levitation))
                    lesson.ReportError(Station.Levitation, "object dropped");
                ResetToStart();
            }
        }

        public void ResetToStart()
        {
            if (_rb)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
            }
            transform.SetPositionAndRotation(_startPos, _startRot);
        }
    }
}
