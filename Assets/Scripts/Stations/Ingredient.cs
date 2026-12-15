using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using WizardsApprentice.Interaction;

namespace WizardsApprentice.Stations
{
    /// <summary>A potion ingredient (A, B or C). XRGrabInteractable + Rigidbody + ReturnToStand on the same object.</summary>
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody), typeof(ReturnToStand))]
    public class Ingredient : MonoBehaviour
    {
        [Tooltip("Letter used by the recipe: A, B or C.")]
        [SerializeField] string id = "A";

        XRGrabInteractable grab;
        ReturnToStand stand;

        public string Id => id;
        public bool IsHeld => grab.isSelected;
        /// <summary>The hand that last held the ingredient (for haptic feedback).</summary>
        public XRBaseInputInteractor LastHolder { get; private set; }

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            stand = GetComponent<ReturnToStand>();
            grab.selectEntered.AddListener(a => LastHolder = a.interactorObject as XRBaseInputInteractor);
        }

        public void Haptic(float amplitude, float duration)
        {
            if (LastHolder != null) LastHolder.SendHapticImpulse(amplitude, duration);
        }

        public void SendBack() { gameObject.SetActive(true); stand.ResetNow(); }
        public void Consume() => gameObject.SetActive(false);
    }
}
