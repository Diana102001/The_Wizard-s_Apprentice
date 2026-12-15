using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace WizardsApprentice.Interaction
{
    /// <summary>
    /// Sends an object back to its stand if it is dropped and left alone, or falls out of the room.
    /// Put it on the wand (and on the feather / ingredients) so beginners never lose them.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public class ReturnToStand : MonoBehaviour
    {
        [Tooltip("Where the object goes back to. Leave empty to use its start position.")]
        [SerializeField] Transform standPoint;
        [SerializeField] float returnDelay = 3f;
        [SerializeField] float fallLimitY = -2f;

        XRGrabInteractable grab;
        Rigidbody body;
        Vector3 startPos;
        Quaternion startRot;
        float releasedAt = -1f;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            body = GetComponent<Rigidbody>();
            startPos = transform.position;
            startRot = transform.rotation;
            grab.selectEntered.AddListener(_ => releasedAt = -1f);
            grab.selectExited.AddListener(_ => releasedAt = Time.time);
        }

        void Update()
        {
            if (grab.isSelected) return;
            bool waitedTooLong = releasedAt >= 0f && Time.time - releasedAt > returnDelay;
            if (waitedTooLong || transform.position.y < fallLimitY) ResetNow();
        }

        public void ResetNow()
        {
            releasedAt = -1f;
            body.linearVelocity = Vector3.zero;   // Unity 6 name (Unity 2022: body.velocity)
            body.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(
                standPoint != null ? standPoint.position : startPos,
                standPoint != null ? standPoint.rotation : startRot);
        }
    }
}
