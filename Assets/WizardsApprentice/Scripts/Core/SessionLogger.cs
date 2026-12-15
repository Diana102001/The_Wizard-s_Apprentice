// Writes one CSV line per event, for the test section of the report.
// File: <persistentDataPath>/wizard_log.csv
//   On Quest: /sdcard/Android/data/<package name>/files/wizard_log.csv  (copy it with Meta Quest Developer Hub or `adb pull`)
//   In the Editor: the path is printed in the Console at start.
using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace WizardsApprentice.Core
{
    public class SessionLogger : MonoBehaviour
    {
        public string fileName = "wizard_log.csv";
        [Tooltip("Set before each test participant, or leave 0 to auto-increment")]
        public int participantId = 0;
        [Tooltip("Free label, e.g. 'gesture' or 'menu' for the spell input condition")]
        public string condition = "gesture";

        string _path;

        void Awake()
        {
            if (participantId <= 0)
            {
                participantId = PlayerPrefs.GetInt("wizard_participant", 0) + 1;
                PlayerPrefs.SetInt("wizard_participant", participantId);
                PlayerPrefs.Save();
            }
            _path = Path.Combine(Application.persistentDataPath, fileName);
            if (!File.Exists(_path))
                File.AppendAllText(_path, "timestamp,participant,condition,station,event,detail,value\n");
            Debug.Log($"[SessionLogger] participant {participantId}, logging to {_path}");
        }

        public void Log(string station, string evt, string detail, float value)
        {
            string line = string.Join(",",
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                participantId.ToString(),
                Clean(condition),
                Clean(station),
                Clean(evt),
                Clean(detail),
                value.ToString("0.###", CultureInfo.InvariantCulture));
            try { File.AppendAllText(_path, line + "\n"); }
            catch (Exception e) { Debug.LogWarning("[SessionLogger] " + e.Message); }
        }

        static string Clean(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace(",", ";").Replace("\n", " ");
    }
}
