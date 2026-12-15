using System.Collections;
using TMPro;
using UnityEngine;

namespace WizardsApprentice.UI
{
    /// <summary>
    /// Floating instruction book. Shows the current instruction on a world-space TextMeshPro,
    /// gently bobs in the air and turns to face the user so it is always readable.
    /// </summary>
    public class InstructionBook : MonoBehaviour
    {
        [SerializeField] TMP_Text pageText;
        [SerializeField] AudioSource pageTurnSound;
        [Tooltip("Leave empty to use the main camera (the headset).")]
        [SerializeField] Transform user;
        [SerializeField] bool faceUser = true;
        [SerializeField] float bobHeight = 0.03f;
        [SerializeField] float bobSpeed = 1.2f;
        [SerializeField] float fadeTime = 0.25f;

        Vector3 basePosition;

        void Start()
        {
            basePosition = transform.position;
            if (user == null && Camera.main != null) user = Camera.main.transform;
        }

        void Update()
        {
            transform.position = basePosition + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;

            if (faceUser && user != null)
            {
                Vector3 toUser = transform.position - user.position;
                toUser.y = 0f;
                if (toUser.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toUser), Time.deltaTime * 3f);
            }
        }

        /// <summary>Move the book next to a station (call from LessonManager.onStepStarted if wanted).</summary>
        public void MoveTo(Transform anchor) => basePosition = anchor.position;

        public void ShowInstruction(string text)
        {
            if (pageText == null) return;
            StopAllCoroutines();
            StartCoroutine(TurnPage(text));
        }

        IEnumerator TurnPage(string text)
        {
            if (pageTurnSound != null) pageTurnSound.Play();
            for (float t = 0; t < fadeTime; t += Time.deltaTime) { pageText.alpha = 1f - t / fadeTime; yield return null; }
            pageText.text = text;
            for (float t = 0; t < fadeTime; t += Time.deltaTime) { pageText.alpha = t / fadeTime; yield return null; }
            pageText.alpha = 1f;
        }
    }
}
