// Shows time and errors per station and the spell recognition rate when the lesson ends.
// Hook a world-space UI Button's OnClick to Restart().
using System.Text;
using TMPro;
using UnityEngine;
using WizardsApprentice.Spells;

namespace WizardsApprentice.Core
{
    public class ResultsBoard : MonoBehaviour
    {
        public TMP_Text text;
        public SpellStation spellStation;
        [Tooltip("Root object of the board, hidden until the lesson ends")]
        public GameObject boardRoot;

        LessonManager _lesson;

        void Start()
        {
            _lesson = LessonManager.Instance;
            if (boardRoot) boardRoot.SetActive(false);
            if (_lesson != null) _lesson.StationStarted += OnStationStarted;
        }

        void OnDestroy()
        {
            if (_lesson != null) _lesson.StationStarted -= OnStationStarted;
        }

        void OnStationStarted(Station s)
        {
            if (s != Station.Results) return;
            if (boardRoot) boardRoot.SetActive(true);
            Refresh();
        }

        public void Refresh()
        {
            if (text == null || _lesson == null) return;
            var sb = new StringBuilder();
            sb.AppendLine("<b>Your results</b>\n");
            foreach (Station s in new[] { Station.Levitation, Station.Potion, Station.Spells })
            {
                _lesson.StationDurations.TryGetValue(s, out float t);
                _lesson.StationErrors.TryGetValue(s, out int e);
                sb.AppendLine($"{s,-11}  {t,5:0.0} s   {e} error(s)");
            }
            if (spellStation != null && spellStation.Attempts > 0)
                sb.AppendLine($"\nSpells recognised: {spellStation.Correct}/{spellStation.Attempts}  ({100f * spellStation.Correct / spellStation.Attempts:0}%)");
            sb.AppendLine($"\nTotal time: {_lesson.TotalTime:0} s");
            int stars = _lesson.TotalErrors == 0 ? 3 : _lesson.TotalErrors <= 3 ? 2 : 1;
            sb.AppendLine($"Grade: {stars}/3 stars");
            text.text = sb.ToString();
        }

        public void Restart() => _lesson?.RestartLesson();
    }
}
