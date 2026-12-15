using UnityEngine;
using WizardsApprentice.Lesson;

namespace WizardsApprentice.Stations
{
    /// <summary>
    /// Trigger zone above the pedestal. When the feather is released inside it during the
    /// Levitation step, the feather floats in place, the pedestal lights up and the step is completed.
    /// Needs a trigger Collider on this object (or a child) and a Rigidbody on the feather.
    /// </summary>
    public class LevitationPedestal : MonoBehaviour
    {
        [SerializeField] Transform hoverPoint;
        [SerializeField] Light pedestalLight;
        [SerializeField] Renderer pedestalRenderer;
        [SerializeField] Color successColor = new Color(0.3f, 1f, 0.6f);
        [SerializeField] ParticleSystem successBurst;
        [SerializeField] AudioSource chime;
        [SerializeField, Range(0f, 1f)] float hapticAmplitude = 0.6f;

        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        Feather placed;

        void Start()
        {
            SetLit(false);
            if (LessonManager.Instance != null) LessonManager.Instance.LessonRestarted += ResetStation;
        }

        void OnDestroy()
        {
            if (LessonManager.Instance != null) LessonManager.Instance.LessonRestarted -= ResetStation;
        }

        void OnTriggerStay(Collider other)
        {
            if (placed != null) return;
            var lesson = LessonManager.Instance;
            if (lesson == null || lesson.CurrentStep != LessonStep.Levitation) return;

            var feather = other.GetComponentInParent<Feather>();
            if (feather == null || feather.IsHeld) return;   // wait until the user lets go

            placed = feather;
            feather.LockAt(hoverPoint != null ? hoverPoint : transform);
            SetLit(true);
            if (successBurst != null) successBurst.Play();
            if (chime != null) chime.Play();
            lesson.CompleteStep(LessonStep.Levitation);
        }

        public void ResetStation()
        {
            if (placed != null) placed.Unlock();
            placed = null;
            SetLit(false);
        }

        void SetLit(bool on)
        {
            if (pedestalLight != null) pedestalLight.enabled = on;
            if (pedestalRenderer != null)
            {
                pedestalRenderer.material.EnableKeyword("_EMISSION");
                pedestalRenderer.material.SetColor(EmissionColor, on ? successColor * 2f : Color.black);
            }
        }
    }
}
