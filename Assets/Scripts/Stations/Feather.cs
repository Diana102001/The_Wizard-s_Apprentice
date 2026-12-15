using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace WizardsApprentice.Stations
{
    /// <summary>
    /// The feather of the levitation station. Needs XRGrabInteractable + Rigidbody (+ ReturnToStand).
    /// Pick it up from a distance with the ray of the controller; it sparkles while held.
    /// The pedestal can lock it in the air once it is placed.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public class Feather : MonoBehaviour
    {
        [SerializeField] ParticleSystem sparkleTrail;
        [SerializeField] float bobHeight = 0.02f;
        [SerializeField] float bobSpeed = 2f;

        XRGrabInteractable grab;
        Rigidbody body;
        Transform lockPoint;
        Vector3 startPos;
        Quaternion startRot;

        public bool IsHeld => grab.isSelected;
        public bool IsLocked => lockPoint != null;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            startPos = transform.position;
            startRot = transform.rotation;
        }

        void OnEnable()
        {
            grab.selectEntered.AddListener(_ => SetSparkle(true));
            grab.selectExited.AddListener(_ => SetSparkle(false));
        }

        void Update()
        {
            if (lockPoint == null) return;
            transform.position = lockPoint.position + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.Rotate(Vector3.up, 20f * Time.deltaTime, Space.World);
        }

        /// <summary>Make the feather float above the pedestal and stop it from being grabbed.</summary>
        public void LockAt(Transform point)
        {
            lockPoint = point;
            body.isKinematic = true;
            grab.enabled = false;
            SetSparkle(true);
        }

        /// <summary>Back to the table, grabbable again (lesson restart).</summary>
        public void Unlock()
        {
            lockPoint = null;
            grab.enabled = true;
            body.isKinematic = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(startPos, startRot);
            SetSparkle(false);
        }

        void SetSparkle(bool on)
        {
            if (sparkleTrail == null) return;
            var emission = sparkleTrail.emission;
            emission.enabled = on;
            if (on && !sparkleTrail.isPlaying) sparkleTrail.Play();
        }
    }
}
