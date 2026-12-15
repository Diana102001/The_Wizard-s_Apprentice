using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using WizardsApprentice.Lesson;

namespace WizardsApprentice.Data
{
    /// <summary>
    /// Writes one CSV line per event to Application.persistentDataPath/results.csv.
    /// On Quest: /sdcard/Android/data/&lt;package&gt;/files/results.csv (copy it with SideQuest or adb pull).
    /// Columns: session, timestamp, step, event, value, detail
    /// </summary>
    public class PerformanceLogger : MonoBehaviour
    {
        [SerializeField] string fileName = "results.csv";

        string path;
        string sessionId;

        public string FilePath => path;

        void Awake()
        {
            path = Path.Combine(Application.persistentDataPath, fileName);
            if (!File.Exists(path))
                File.WriteAllText(path, "session,timestamp,step,event,value,detail\n");
        }

        public void BeginSession()
        {
            sessionId = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Write("Lesson", "start", "", "");
        }

        public void LogStep(LessonStep step, float seconds, int errors)
        {
            Write(step.ToString(), "duration_s", seconds.ToString("F2", CultureInfo.InvariantCulture), "");
            Write(step.ToString(), "errors", errors.ToString(), "");
        }

        public void LogEvent(LessonStep step, string evt, string detail) => Write(step.ToString(), evt, "", detail);

        /// <summary>For the spell station: log each recognition attempt (recognised or not, and the score).</summary>
        public void LogGesture(string expected, string recognised, float score) =>
            Write(LessonStep.SpellCasting.ToString(), expected == recognised ? "gesture_ok" : "gesture_fail",
                  score.ToString("F2", CultureInfo.InvariantCulture), $"{expected}->{recognised}");

        public void EndSession(float totalSeconds, int totalErrors)
        {
            Write("Lesson", "total_s", totalSeconds.ToString("F2", CultureInfo.InvariantCulture), "");
            Write("Lesson", "total_errors", totalErrors.ToString(), "");
        }

        void Write(string step, string evt, string value, string detail)
        {
            string line = $"{sessionId},{DateTime.Now:O},{step},{evt},{value},{detail.Replace(',', ';')}\n";
            try { File.AppendAllText(path, line); }
            catch (Exception e) { Debug.LogWarning($"[PerformanceLogger] {e.Message}"); }
        }
    }
}
