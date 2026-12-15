using System.Text;
using TMPro;
using UnityEngine;
using WizardsApprentice.Lesson;

namespace WizardsApprentice.UI
{
    /// <summary>
    /// World-space board that shows the results at the end of the lesson:
    /// time and errors per station, total time and recognition rate of the spells.
    /// Turns to face the user. Put it on the board object with a TMP_Text child.
    /// </summary>
    public class ResultsBoard : MonoBehaviour
    {
        [SerializeField] TMP_Text text;
        [Tooltip("Objects shown only on the Results step (the board itself, the restart button...). Leave empty to show/hide this object's children.")]
        [SerializeField] GameObject[] showOnResults;
        [SerializeField] bool faceUser = true;
        [SerializeField] AudioSource fanfare;

        Transform user;

        void Start()
        {
            if (Camera.main != null) user = Camera.main.transform;
            if (LessonManager.Instance != null)
            {
                LessonManager.Instance.StepStarted += OnStepStarted;
                LessonManager.Instance.LessonRestarted += Hide;
            }
            Hide();
        }

        void OnDestroy()
        {
            if (LessonManager.Instance == null) return;
            LessonManager.Instance.StepStarted -= OnStepStarted;
            LessonManager.Instance.LessonRestarted -= Hide;
        }

        void Update()
        {
            if (!faceUser || user == null) return;
            Vector3 away = transform.position - user.position; away.y = 0f;
            if (away.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(away), Time.deltaTime * 3f);
        }

        void OnStepStarted(LessonStep step)
        {
            if (step != LessonStep.Results) return;
            Fill(LessonManager.Instance);
            SetVisible(true);
            if (fanfare != null) fanfare.Play();
        }

        void Hide() => SetVisible(false);

        void SetVisible(bool on)
        {
            if (showOnResults == null) return;
            foreach (var go in showOnResults) if (go != null) go.SetActive(on);
        }

        void Fill(LessonManager lesson)
        {
            if (text == null) return;
            var sb = new StringBuilder();
            sb.AppendLine("<b>Lesson complete!</b>\n");
            AppendLine(sb, "Wand", LessonStep.PickUpWand, lesson);
            AppendLine(sb, "Levitation", LessonStep.Levitation, lesson);
            AppendLine(sb, "Potion", LessonStep.PotionBrewing, lesson);
            AppendLine(sb, "Spells", LessonStep.SpellCasting, lesson);
            float total = Time.time - lesson.LessonStartTime;
            sb.AppendLine();
            sb.AppendLine($"Total time: {Mathf.FloorToInt(total / 60)}:{Mathf.FloorToInt(total % 60):00}");
            sb.AppendLine($"Total errors: {lesson.TotalErrors}");
            sb.AppendLine($"Spell recognition: {lesson.GestureSuccesses}/{lesson.GestureAttempts} ({lesson.RecognitionRate * 100f:F0} %)");
            text.text = sb.ToString();
        }

        static void AppendLine(StringBuilder sb, string label, LessonStep step, LessonManager lesson)
        {
            lesson.StepDurations.TryGetValue(step, out float seconds);
            sb.AppendLine($"{label,-11} {seconds,5:F1} s   {lesson.GetErrors(step)} err.");
        }
    }
}
