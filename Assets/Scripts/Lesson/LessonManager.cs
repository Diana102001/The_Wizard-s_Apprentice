using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using WizardsApprentice.Data;
using WizardsApprentice.UI;

namespace WizardsApprentice.Lesson
{
    /// <summary>
    /// Lesson state machine. Keeps the current step, shows its instruction in the book,
    /// times each station and counts errors. Stations call CompleteStep / ReportError.
    /// Put one in the scene (e.g. on an empty "LessonManager" object).
    /// </summary>
    public class LessonManager : MonoBehaviour
    {
        public static LessonManager Instance { get; private set; }

        [Serializable]
        public class StepInfo
        {
            public LessonStep step;
            [TextArea(2, 4)] public string instruction;
            [Tooltip("Optional teleport anchor of the station, highlighted when the step starts.")]
            public GameObject stationHighlight;
            [Tooltip("Optional point where the instruction book floats during this step.")]
            public Transform bookAnchor;
        }

        [SerializeField] InstructionBook instructionBook;
        [SerializeField] PerformanceLogger logger;
        [SerializeField] List<StepInfo> steps = new List<StepInfo>
        {
            new StepInfo { step = LessonStep.PickUpWand,    instruction = "Welcome, apprentice!\nPick up your wand from its stand." },
            new StepInfo { step = LessonStep.Levitation,    instruction = "Levitation\nPoint your wand at the feather, hold the trigger and place it on the pedestal." },
            new StepInfo { step = LessonStep.PotionBrewing, instruction = "Potion brewing\nAdd ingredient A (red), then B (green), stir 3 times, then add C (yellow)." },
            new StepInfo { step = LessonStep.SpellCasting,  instruction = "Spell casting\nHold the trigger and draw a circle, a zigzag or a triangle at the target." },
            new StepInfo { step = LessonStep.Results,       instruction = "Well done!\nLook at the results board. Press restart to try again." },
        };

        public UnityEvent<LessonStep> onStepStarted;
        public UnityEvent<LessonStep> onStepCompleted;
        public UnityEvent<LessonStep> onError;

        /// <summary>Raised on every restart (stations reset themselves here).</summary>
        public event Action LessonRestarted;
        /// <summary>C# event version of onStepStarted, for scripts (stations, results board).</summary>
        public event Action<LessonStep> StepStarted;

        public PerformanceLogger Logger => logger;
        public int GestureAttempts { get; private set; }
        public int GestureSuccesses { get; private set; }
        public float RecognitionRate => GestureAttempts == 0 ? 0f : (float)GestureSuccesses / GestureAttempts;

        public LessonStep CurrentStep { get; private set; }
        public float LessonStartTime { get; private set; }

        readonly Dictionary<LessonStep, float> stepDurations = new Dictionary<LessonStep, float>();
        readonly Dictionary<LessonStep, int> stepErrors = new Dictionary<LessonStep, int>();
        float stepStartTime;

        public IReadOnlyDictionary<LessonStep, float> StepDurations => stepDurations;
        public IReadOnlyDictionary<LessonStep, int> StepErrors => stepErrors;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Start() => RestartLesson();

        public void RestartLesson()
        {
            stepDurations.Clear();
            stepErrors.Clear();
            GestureAttempts = 0;
            GestureSuccesses = 0;
            LessonStartTime = Time.time;
            if (logger != null) logger.BeginSession();
            LessonRestarted?.Invoke();
            StartStep(LessonStep.PickUpWand);
        }

        /// <summary>Called by a station when its step is done. Ignored if it is not the current step.</summary>
        public void CompleteStep(LessonStep step)
        {
            if (step != CurrentStep || step == LessonStep.Results) return;

            stepDurations[step] = Time.time - stepStartTime;
            if (logger != null) logger.LogStep(step, stepDurations[step], GetErrors(step));
            onStepCompleted?.Invoke(step);

            StartStep(step + 1);
        }

        /// <summary>Called by a station when the user makes a mistake (wrong ingredient, missed spell...).</summary>
        public void ReportError(LessonStep step, string reason = "")
        {
            stepErrors[step] = GetErrors(step) + 1;
            if (logger != null) logger.LogEvent(step, "error", reason);
            onError?.Invoke(step);
        }

        /// <summary>Spell station: count one recognition attempt (for the recognition rate).</summary>
        public void RecordGesture(bool recognised)
        {
            GestureAttempts++;
            if (recognised) GestureSuccesses++;
        }

        /// <summary>Show a short hint in the book without changing the step (e.g. "Stir 1/3").</summary>
        public void ShowHint(string text)
        {
            if (instructionBook != null) instructionBook.ShowInstruction(text);
        }

        public int GetErrors(LessonStep step) => stepErrors.TryGetValue(step, out var n) ? n : 0;

        public int TotalErrors
        {
            get { int total = 0; foreach (var n in stepErrors.Values) total += n; return total; }
        }

        void StartStep(LessonStep step)
        {
            CurrentStep = step;
            stepStartTime = Time.time;

            foreach (var info in steps)
                if (info.stationHighlight != null) info.stationHighlight.SetActive(info.step == step);

            var current = steps.Find(s => s.step == step);
            if (instructionBook != null && current != null)
            {
                if (current.bookAnchor != null) instructionBook.MoveTo(current.bookAnchor);
                instructionBook.ShowInstruction(current.instruction);
            }

            if (step == LessonStep.Results && logger != null)
                logger.EndSession(Time.time - LessonStartTime, TotalErrors);

            StepStarted?.Invoke(step);
            onStepStarted?.Invoke(step);
        }
    }
}
