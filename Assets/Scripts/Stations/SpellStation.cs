using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using WizardsApprentice.Interaction;
using WizardsApprentice.Lesson;

namespace WizardsApprentice.Stations
{
    /// <summary>
    /// Spell station. While the user holds the trigger of the hand holding the wand, the wand tip is recorded;
    /// on release the stroke is projected on a plane facing the user and classified by the $1 recognizer
    /// (circle, zig-zag, triangle). The user must cast the 3 spells of the sequence in order.
    /// Needs: Wand (with XRGrabInteractable), a target Transform, optionally a LineRenderer for the trail.
    /// </summary>
    public class SpellStation : MonoBehaviour
    {
        [Serializable]
        public class Spell
        {
            [Tooltip("Template name in DollarRecognizer: circle, zig-zag or triangle.")] public string shape = "circle";
            public string displayName = "Circle";
            public Color color = Color.cyan;
        }

        [SerializeField] Wand wand;
        [SerializeField] Transform target;
        [SerializeField] LineRenderer trail;
        [SerializeField] TMP_Text signText;
        [SerializeField] List<Spell> sequence = new List<Spell>
        {
            new Spell { shape = "circle",   displayName = "Circle",   color = new Color(0.3f, 0.8f, 1f) },
            new Spell { shape = "zig-zag",  displayName = "Zig-zag",  color = new Color(1f, 0.9f, 0.2f) },
            new Spell { shape = "triangle", displayName = "Triangle", color = new Color(1f, 0.4f, 0.8f) },
        };
        [SerializeField, Range(0.3f, 0.95f)] float minScore = 0.7f;
        [SerializeField] float minPointDistance = 0.01f;
        [SerializeField] int minPoints = 12;
        [SerializeField] float minSize = 0.08f;        // metres, smaller strokes are ignored
        [SerializeField] float projectileSeconds = 0.6f;
        [SerializeField] AudioSource castSound;
        [SerializeField] AudioSource fizzleSound;
        [SerializeField] ParticleSystem targetHitFx;
        [SerializeField] Renderer targetRenderer;

        DollarRecognizer recognizer;
        HashSet<string> allowed;
        XRGrabInteractable wandGrab;
        readonly List<Vector3> worldPoints = new List<Vector3>();
        bool drawing;
        int index;
        Vector3 planeOrigin, planeRight;

        void Awake()
        {
            recognizer = new DollarRecognizer();
            allowed = new HashSet<string>();
            foreach (var s in sequence) allowed.Add(s.shape);
        }

        void Start()
        {
            if (wand == null) wand = FindFirstObjectByType<Wand>();
            wandGrab = wand.GetComponent<XRGrabInteractable>();
            wandGrab.activated.AddListener(OnTriggerDown);
            wandGrab.deactivated.AddListener(OnTriggerUp);
            if (trail != null) { trail.positionCount = 0; trail.useWorldSpace = true; }
            if (LessonManager.Instance != null)
            {
                LessonManager.Instance.LessonRestarted += ResetStation;
                LessonManager.Instance.StepStarted += OnStepStarted;
            }
        }

        void OnDestroy()
        {
            if (wandGrab != null) { wandGrab.activated.RemoveListener(OnTriggerDown); wandGrab.deactivated.RemoveListener(OnTriggerUp); }
            if (LessonManager.Instance == null) return;
            LessonManager.Instance.LessonRestarted -= ResetStation;
            LessonManager.Instance.StepStarted -= OnStepStarted;
        }

        void OnStepStarted(LessonStep step)
        {
            if (step != LessonStep.SpellCasting) return;
            index = 0;
            ShowExpected();
        }

        void ResetStation()
        {
            index = 0; drawing = false; worldPoints.Clear();
            if (trail != null) trail.positionCount = 0;
            if (signText != null) signText.text = "";
        }

        void ShowExpected()
        {
            if (index >= sequence.Count) return;
            var s = sequence[index];
            string msg = $"Spell {index + 1}/{sequence.Count}: draw a {s.displayName.ToLower()}";
            if (signText != null) signText.text = $"{s.displayName}";
            LessonManager.Instance.ShowHint("Spell casting\n" + msg);
        }

        // ---------------- drawing ----------------

        void OnTriggerDown(ActivateEventArgs _)
        {
            var lesson = LessonManager.Instance;
            if (lesson == null || lesson.CurrentStep != LessonStep.SpellCasting) return;

            drawing = true;
            worldPoints.Clear();
            var head = Camera.main != null ? Camera.main.transform : transform;
            Vector3 fwd = head.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            fwd.Normalize();
            planeRight = Vector3.Cross(Vector3.up, fwd);   // user's right
            planeOrigin = wand.Tip.position;
            if (trail != null)
            {
                trail.positionCount = 0;
                trail.startColor = trail.endColor = sequence[Mathf.Min(index, sequence.Count - 1)].color;
            }
            AddPoint();
        }

        void Update()
        {
            if (drawing) AddPoint();
        }

        void AddPoint()
        {
            Vector3 p = wand.Tip.position;
            if (worldPoints.Count > 0 && (p - worldPoints[worldPoints.Count - 1]).sqrMagnitude < minPointDistance * minPointDistance) return;
            worldPoints.Add(p);
            if (trail != null) { trail.positionCount = worldPoints.Count; trail.SetPosition(worldPoints.Count - 1, p); }
        }

        void OnTriggerUp(DeactivateEventArgs _)
        {
            if (!drawing) return;
            drawing = false;
            Classify();
            if (trail != null) StartCoroutine(FadeTrail());
        }

        IEnumerator FadeTrail()
        {
            yield return new WaitForSeconds(0.6f);
            if (!drawing && trail != null) trail.positionCount = 0;
        }

        // ---------------- recognition ----------------

        void Classify()
        {
            var lesson = LessonManager.Instance;
            if (lesson == null || lesson.CurrentStep != LessonStep.SpellCasting || index >= sequence.Count) return;
            if (worldPoints.Count < minPoints) { lesson.ShowHint("Spell casting\nToo short - hold the trigger and draw bigger."); return; }

            var pts = new List<Vector2>(worldPoints.Count);
            Vector3 up = Vector3.up;
            foreach (var p in worldPoints)
            {
                Vector3 d = p - planeOrigin;
                pts.Add(new Vector2(Vector3.Dot(d, planeRight), Vector3.Dot(d, up)));
            }
            var rect = DollarRecognizer.BoundingBox(pts.ToArray());
            if (rect.width < minSize * 0.25f || rect.height < minSize * 0.25f || Mathf.Max(rect.width, rect.height) < minSize)
            { lesson.ShowHint("Spell casting\nToo small - draw a bigger shape in front of you."); return; }

            // The user can draw in either direction: keep the better of the stroke and its reverse.
            string name = "No match."; float score = 0f;
            try
            {
                var a = recognizer.Recognize(new List<Vector2>(pts), false, allowed);
                pts.Reverse();
                var b = recognizer.Recognize(new List<Vector2>(pts), false, allowed);
                var best = b.score > a.score ? b : a;
                name = best.name; score = best.score;
            }
            catch (Exception e) { Debug.LogWarning($"[SpellStation] recognizer error: {e.Message}"); }

            string expected = sequence[index].shape;
            bool ok = name == expected && score >= minScore;

            lesson.RecordGesture(ok);
            if (lesson.Logger != null) lesson.Logger.LogGesture(expected, ok ? expected : (score >= minScore ? name : "none"), score);

            if (ok) StartCoroutine(Cast(sequence[index]));
            else Fizzle(name, score);
        }

        void Fizzle(string name, float score)
        {
            if (fizzleSound != null) fizzleSound.Play();
            wand.Pulse(1f, 0.3f);
            LessonManager.Instance.ReportError(LessonStep.SpellCasting, $"expected {sequence[index].shape} got {name} ({score:F2})");
            LessonManager.Instance.ShowHint($"Spell casting\nThe spell fizzled - try again: draw a {sequence[index].displayName.ToLower()}.");
        }

        IEnumerator Cast(Spell spell)
        {
            if (castSound != null) castSound.Play();
            wand.Pulse(0.7f, 0.2f);

            var bolt = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(bolt.GetComponent<Collider>());
            bolt.transform.localScale = Vector3.one * 0.1f;
            var r = bolt.GetComponent<Renderer>();
            r.material.color = spell.color;
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor("_EmissionColor", spell.color * 2f);

            Vector3 from = wand.Tip.position;
            Vector3 to = target != null ? target.position : from + wand.Tip.forward * 3f;
            for (float t = 0f; t < projectileSeconds; t += Time.deltaTime)
            {
                bolt.transform.position = Vector3.Lerp(from, to, t / projectileSeconds);
                yield return null;
            }
            Destroy(bolt);

            if (targetHitFx != null) targetHitFx.Play();
            if (targetRenderer != null) StartCoroutine(Flash(targetRenderer, spell.color));

            index++;
            if (index >= sequence.Count) LessonManager.Instance.CompleteStep(LessonStep.SpellCasting);
            else ShowExpected();
        }

        IEnumerator Flash(Renderer r, Color c)
        {
            Color original = r.material.color;
            r.material.color = c;
            yield return new WaitForSeconds(0.4f);
            r.material.color = original;
        }
    }
}
