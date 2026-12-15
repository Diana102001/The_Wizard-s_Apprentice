// Floating instruction book: a world-space Canvas with two TextMeshPro texts.
// Optional: gently floats up and down and turns towards the player.
using TMPro;
using UnityEngine;

namespace WizardsApprentice.Core
{
    public class InstructionBook : MonoBehaviour
    {
        public TMP_Text titleText;
        public TMP_Text bodyText;
        public AudioClip pageTurnSound;

        [Header("Motion")]
        public bool floatUpDown = true;
        public float floatAmplitude = 0.03f;
        public float floatSpeed = 1.2f;
        public bool facePlayer = true;

        Vector3 _basePos;

        void Start() => _basePos = transform.position;

        public void Show(string title, string body)
        {
            if (titleText) titleText.text = title;
            if (bodyText) bodyText.text = body;
            if (pageTurnSound) AudioSource.PlayClipAtPoint(pageTurnSound, transform.position, 0.6f);
        }

        /// Move the book to a new spot (e.g. next to the current station).
        public void MoveTo(Transform anchor)
        {
            if (anchor == null) return;
            _basePos = anchor.position;
            transform.position = _basePos;
        }

        void LateUpdate()
        {
            if (floatUpDown)
                transform.position = _basePos + Vector3.up * Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;

            if (facePlayer && Camera.main)
            {
                Vector3 dir = transform.position - Camera.main.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }
}
