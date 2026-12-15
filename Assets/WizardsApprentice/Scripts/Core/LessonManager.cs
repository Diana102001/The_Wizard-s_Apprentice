// Drives the lesson: Pick up wand -> Levitation -> Potion -> Spells -> Results.
// Stations listen to StationStarted and call Complete()/ReportError() on this manager.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace WizardsApprentice.Core
{
    public enum Station { PickWand = 0, Levitation = 1, Potion = 2, Spells = 3, Results = 4 }

    public class LessonManager : MonoBehaviour
    {
        [Serializable]
        public class StationInfo
        {
            public Station station;
            [Tooltip("Shown in the instruction book when the station starts")]
            public string title;
            [TextArea(2, 5)] public string instruction;
            [Tooltip("Optional: objects enabled only while this station is active (e.g. a glowing marker)")]
            public GameObject[] activeOnlyDuringStation;
            [Tooltip("Optional: where the player is teleported/looks next (used by the arrow hint)")]
            public Transform location;
            public UnityEvent onStarted;
        }

        public static LessonManager Instance { get; private set; }

        [Header("References")]
        public InstructionBook book;
        public SessionLogger logger;

        [Header("Feedback")]
        public AudioClip stationCompleteSound;
        public AudioClip errorSound;

        [Header("Stations (in order)")]
        public List<StationInfo> stations = new List<StationInfo>
        {
            new StationInfo { station = Station.PickWand,   title = "Welcome, apprentice!",  instruction = "Pick up your wand from the stand.\nHold it with the grip button." },
            new StationInfo { station = Station.Levitation, title = "Lesson 1 – Levitation", instruction = "Point your wand at the feather, hold the grip button and guide it onto the glowing pedestal." },
            new StationInfo { station = Station.Potion,     title = "Lesson 2 – Potions",    instruction = "Follow the recipe. Drop each ingredient into the cauldron in the right order." },
            new StationInfo { station = Station.Spells,     title = "Lesson 3 – Spells",     instruction = "Hold the trigger and draw the shape in the air, then release to cast." },
            new StationInfo { station = Station.Results,    title = "Lesson complete!",      instruction = "Look at your results on the board." },
        };

        public Station Current { get; private set; } = Station.PickWand;
        public event Action<Station> StationStarted;
        public event Action<Station> StationCompleted;

        // simple summary for the results board
        public readonly Dictionary<Station, float> StationDurations = new Dictionary<Station, float>();
        public readonly Dictionary<Station, int> StationErrors = new Dictionary<Station, int>();
        float _stationStartTime;
        float _lessonStartTime;

        void Awake()
        {
            Instance = this;
            if (logger == null) logger = FindAnyObjectByType<SessionLogger>();
        }

        void Start()
        {
            _lessonStartTime = Time.time;
            logger?.Log("Lesson", "start", "", 0);
            StartStation(Station.PickWand);
        }

        public bool IsActive(Station s) => Current == s;

        public float TotalTime => Time.time - _lessonStartTime;

        public int TotalErrors
        {
            get { int n = 0; foreach (var kv in StationErrors) n += kv.Value; return n; }
        }

        public void Complete(Station s)
        {
            if (s != Current) return;
            float dt = Time.time - _stationStartTime;
            StationDurations[s] = dt;
            logger?.Log(s.ToString(), "complete", "", dt);
            PlaySound(stationCompleteSound);
            StationCompleted?.Invoke(s);

            if (s == Station.Results) return;
            StartStation((Station)((int)s + 1));
        }

        public void ReportError(Station s, string detail)
        {
            if (!StationErrors.ContainsKey(s)) StationErrors[s] = 0;
            StationErrors[s]++;
            logger?.Log(s.ToString(), "error", detail, StationErrors[s]);
            PlaySound(errorSound);
        }

        /// Stations use this to update the book for sub-steps (e.g. potion step 2/4).
        public void ShowInstruction(string title, string body) => book?.Show(title, body);

        public void RestartLesson()
        {
            logger?.Log("Lesson", "restart", "", TotalTime);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void StartStation(Station s)
        {
            Current = s;
            _stationStartTime = Time.time;
            if (!StationErrors.ContainsKey(s)) StationErrors[s] = 0;

            foreach (var info in stations)
                if (info.activeOnlyDuringStation != null)
                    foreach (var go in info.activeOnlyDuringStation)
                        if (go) go.SetActive(info.station == s);

            var cur = stations.Find(i => i.station == s);
            if (cur != null)
            {
                book?.Show(cur.title, cur.instruction);
                cur.onStarted?.Invoke();
            }
            logger?.Log(s.ToString(), "start", "", 0);
            StationStarted?.Invoke(s);
        }

        void PlaySound(AudioClip clip)
        {
            if (clip == null) return;
            var cam = Camera.main;
            AudioSource.PlayClipAtPoint(clip, cam ? cam.transform.position : transform.position, 0.8f);
        }

#if UNITY_EDITOR
        // Debug shortcut in the Editor / XR Device Simulator: N = skip to next station
        void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.nKey.wasPressedThisFrame)
                Complete(Current);
        }
#endif
    }
}
