// Put on each ingredient (with XRGrabInteractable + Rigidbody + Collider).
// The cauldron consumes it if it is the right one, otherwise sends it back to the shelf.
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace WizardsApprentice.Potion
{
    public class Ingredient : MonoBehaviour
    {
        public string ingredientId = "moonleaf";
        public string displayName = "Moonleaf";
        [Tooltip("If the ingredient falls below this height it goes back to the shelf")]
        public float resetBelowY = 0.05f;

        public bool Consumed { get; private set; }

        Vector3 _startPos;
        Quaternion _startRot;
        Rigidbody _rb;
        XRGrabInteractable _grab;

        void Awake()
        {
            _startPos = transform.position;
            _startRot = transform.rotation;
            _rb = GetComponent<Rigidbody>();
            _grab = GetComponent<XRGrabInteractable>();
        }

        void Update()
        {
            if (!Consumed && transform.position.y < resetBelowY && (_grab == null || !_grab.isSelected))
                ReturnToShelf();
        }

        public void Consume()
        {
            Consumed = true;
            gameObject.SetActive(false); // disabling also releases it from the hand
        }

        public void ReturnToShelf()
        {
            // Briefly disabling the interactable forces the hand to let go.
            if (_grab) _grab.enabled = false;
            if (_rb) { _rb.linearVelocity = Vector3.zero; _rb.angularVelocity = Vector3.zero; }
            transform.SetPositionAndRotation(_startPos, _startRot);
            if (_grab) _grab.enabled = true;
        }

        /// Used when the lesson restarts the station.
        public void ResetIngredient()
        {
            Consumed = false;
            gameObject.SetActive(true);
            ReturnToShelf();
        }
    }
}
