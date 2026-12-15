// Spell lesson: asks for a sequence of spells (e.g. Fire, Shield, Lightning, x2) and checks
// each attempt. Every attempt is logged, so the recognition rate can be computed for the report.
// inputMode = Gesture (draw in the air) or Menu (press a button on a floating menu) -> the comparison
// condition for the tests. Menu buttons call CastFromMenu("Fire") etc.
using System.Collections.Generic;
using UnityEngine;
using WizardsApprentice.Core;

namespace WizardsApprentice.Spells
{
    public class SpellStation : MonoBehaviour
    {
        public enum InputMode { Gesture, Menu }

        public SpellCaster caster;
        public SpellTarget target;
        public InputMode inputMode = InputMode.Gesture;
        [Tooltip("Optional: the floating menu with one button per spell (shown only in Menu mode)")]
        public GameObject spellMenu;

        [Tooltip("Spells requested in order. Each must match a SpellCaster spell name.")]
        public List<string> sequence = new List<string>
        {
            GestureTemplates.Fire, GestureTemplates.Shield, GestureTemplates.Lightning,
            GestureTemplates.Shield, GestureTemplates.Lightning, GestureTemplates.Fire,
        };
        [Tooltip("After this many failed attempts on one spell, move on (so a test never gets stuck)")]
        public int maxAttemptsPerSpell = 4;

        public int Attempts { get; private set; }
        public int Correct { get; private set; }

        int _index;
        int _attemptsThisSpell;
        LessonManager _lesson;

        string Requested => _index < sequence.Count ? sequence[_index] : null;

        void Start()
        {
            _lesson = LessonManager.Instance;
            if (spellMenu) spellMenu.SetActive(false);
            if (_lesson != null) _lesson.StationStarted += OnStationStarted;
            if (caster != null) caster.GestureFinished += OnGestureFinished;
        }

        void OnDestroy()
        {
            if (_lesson != null) _lesson.StationStarted -= OnStationStarted;
            if (caster != null) caster.GestureFinished -= OnGestureFinished;
        }

        void OnStationStarted(Station s)
        {
            bool active = s == Station.Spells;
            if (spellMenu) spellMenu.SetActive(active && inputMode == InputMode.Menu);
            if (caster != null)
            {
                caster.Enabled = inputMode == InputMode.Gesture;
                caster.AimTarget = target ? target.transform : null;
            }
            if (!active) return;

            if (_lesson.logger) _lesson.logger.condition = inputMode.ToString();
            _index = 0; _attemptsThisSpell = 0; Attempts = 0; Correct = 0;
            ShowRequest(null);
        }

        void ShowRequest(string feedback)
        {
            if (Requested == null) return;
            var def = caster ? caster.GetDefinition(Requested) : null;
            string how = inputMode == InputMode.Gesture
                ? $"Hold the trigger, draw <b>{def?.shapeHint}</b> in the air, then release."
                : $"Press the <b>{Requested}</b> button.";
            string body = (feedback != null ? feedback + "\n\n" : "") +
                          $"Spell {_index + 1}/{sequence.Count}: <b>{Requested.ToUpper()}</b>\n{how}";
            _lesson.ShowInstruction("Lesson 3 – Spells", body);
        }

        // gesture mode
        void OnGestureFinished(string recognised, float score)
        {
            if (_lesson == null || !_lesson.IsActive(Station.Spells) || Requested == null) return;
            RegisterAttempt(recognised, score);
        }

        // menu mode (hook UI buttons here)
        public void CastFromMenu(string spellName)
        {
            if (_lesson == null || !_lesson.IsActive(Station.Spells) || Requested == null) return;
            caster?.Cast(spellName);
            RegisterAttempt(spellName, 1f);
        }

        void RegisterAttempt(string recognised, float score)
        {
            Attempts++;
            _attemptsThisSpell++;
            bool ok = recognised == Requested;
            _lesson.logger?.Log("Spells", ok ? "spell_ok" : "spell_wrong",
                $"requested={Requested};recognised={recognised ?? "none"}", score);

            if (ok)
            {
                Correct++;
                Next("<color=#27ae60>Well done!</color>");
            }
            else
            {
                _lesson.ReportError(Station.Spells, $"requested {Requested}, got {recognised ?? "nothing"}");
                if (_attemptsThisSpell >= maxAttemptsPerSpell) Next("Let's try the next one.");
                else ShowRequest(recognised == null
                    ? "<color=#c0392b>The wand did not understand.</color> Draw bigger and slower."
                    : $"<color=#c0392b>That was {recognised}!</color>");
            }
        }

        void Next(string feedback)
        {
            _index++;
            _attemptsThisSpell = 0;
            if (_index >= sequence.Count)
            {
                _lesson.logger?.Log("Spells", "recognition_rate", inputMode.ToString(),
                    Attempts > 0 ? (float)Correct / Attempts : 0f);
                _lesson.Complete(Station.Spells);
            }
            else ShowRequest(feedback);
        }
    }
}
