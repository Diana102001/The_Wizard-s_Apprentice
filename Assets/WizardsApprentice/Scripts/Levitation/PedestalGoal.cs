// Put on the pedestal, next to an XRSocketInteractor.
// When a LevitationObject is snapped into the socket during the Levitation station, the station is complete.
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using WizardsApprentice.Core;

namespace WizardsApprentice.Levitation
{
    [RequireComponent(typeof(XRSocketInteractor))]
    public class PedestalGoal : MonoBehaviour
    {
        public GameObject idleGlow;      // shown while waiting
        public ParticleSystem successFx; // played on success
        public AudioClip successSound;

        XRSocketInteractor _socket;

        void Awake() => _socket = GetComponent<XRSocketInteractor>();

        void OnEnable() => _socket.selectEntered.AddListener(OnPlaced);
        void OnDisable() => _socket.selectEntered.RemoveListener(OnPlaced);

        void OnPlaced(SelectEnterEventArgs args)
        {
            if (args.interactableObject.transform.GetComponent<LevitationObject>() == null) return;

            var lesson = LessonManager.Instance;
            if (lesson == null || !lesson.IsActive(Station.Levitation)) return;

            if (idleGlow) idleGlow.SetActive(false);
            if (successFx) successFx.Play();
            if (successSound) AudioSource.PlayClipAtPoint(successSound, transform.position);
            lesson.Complete(Station.Levitation);
        }
    }
}
