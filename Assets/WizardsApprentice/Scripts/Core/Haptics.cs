// Small helper to vibrate the controller that is holding an object (XR Interaction Toolkit 3.x).
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace WizardsApprentice.Core
{
    public static class Haptics
    {
        public static void Pulse(IXRInteractor interactor, float amplitude = 0.5f, float duration = 0.1f)
        {
            if (interactor == null) return;
            var player = interactor.transform.GetComponentInParent<HapticImpulsePlayer>();
            if (player != null) player.SendHapticImpulse(amplitude, duration);
        }
    }
}
