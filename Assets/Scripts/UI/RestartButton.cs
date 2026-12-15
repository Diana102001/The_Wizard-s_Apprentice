using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using WizardsApprentice.Lesson;

namespace WizardsApprentice.UI
{
    /// <summary>
    /// 3D restart button. Needs an XRSimpleInteractable (and a Collider) on the same object:
    /// press it with the ray (trigger) or poke it. Restarts the lesson.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class RestartButton : MonoBehaviour
    {
        [SerializeField] AudioSource pressSound;
        [SerializeField] float pressDepth = 0.02f;

        XRSimpleInteractable interactable;
        Vector3 restPos;

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            restPos = transform.localPosition;
        }

        void OnEnable() => interactable.selectEntered.AddListener(OnPressed);
        void OnDisable() => interactable.selectEntered.RemoveListener(OnPressed);

        void OnPressed(UnityEngine.XR.Interaction.Toolkit.SelectEnterEventArgs args)
        {
            if (LessonManager.Instance == null || LessonManager.Instance.CurrentStep != LessonStep.Results) return;
            if (pressSound != null) pressSound.Play();
            transform.localPosition = restPos + Vector3.down * pressDepth;
            Invoke(nameof(Release), 0.15f);
            LessonManager.Instance.RestartLesson();
        }

        void Release() => transform.localPosition = restPos;
    }
}
