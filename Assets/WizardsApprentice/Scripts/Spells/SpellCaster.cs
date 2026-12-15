// Records the wand tip while the trigger is held, draws a trail, then recognises the shape.
// The 3D points are projected onto the plane the player was facing when they started drawing,
// so the drawing works from any position and orientation.
using System;
using System.Collections.Generic;
using UnityEngine;
using WizardsApprentice.WandSystem;

namespace WizardsApprentice.Spells
{
    public class SpellCaster : MonoBehaviour
    {
        [Serializable]
        public class SpellDefinition
        {
            public string name = GestureTemplates.Fire;
            [Tooltip("Shape the player must draw (shown in the book)")]
            public string shapeHint = "a triangle";
            public SpellProjectile projectilePrefab;
            public Color color = Color.red;
            public AudioClip castSound;
        }

        [Header("References")]
        public Wand wand;
        [Tooltip("Player head (Main Camera of the XR Origin). Defaults to Camera.main")]
        public Transform head;
        public LineRenderer trail;

        [Header("Recognition")]
        [Range(0.5f, 0.95f)] public float scoreThreshold = 0.70f;
        [Tooltip("Gestures shorter than this (metres of wand-tip travel) are ignored")]
        public float minGestureLength = 0.25f;
        public float minPointSpacing = 0.008f;
        public bool canCastAnytime = false; // false = only during the Spells station

        [Header("Spells")]
        public List<SpellDefinition> spells = new List<SpellDefinition>
        {
            new SpellDefinition { name = GestureTemplates.Fire,      shapeHint = "a triangle",  color = new Color(1f, 0.45f, 0.1f) },
            new SpellDefinition { name = GestureTemplates.Shield,    shapeHint = "a circle",    color = new Color(0.3f, 0.7f, 1f) },
            new SpellDefinition { name = GestureTemplates.Lightning, shapeHint = "the letter Z", color = new Color(1f, 0.95f, 0.3f) },
        };
        public float projectileSpeed = 6f;
        public AudioClip failSound;

        /// (recognisedName or null, score). Fired after every finished gesture.
        public event Action<string, float> GestureFinished;
        /// Fired when a spell is actually cast (from a gesture or from the menu).
        public event Action<string> SpellCast;

        /// Optional target to aim at (set by SpellStation). If null, the spell flies along the wand.
        public Transform AimTarget { get; set; }

        public bool Enabled { get; set; } = true;

        readonly DollarRecognizer _recognizer = new DollarRecognizer();
        readonly List<Vector3> _points = new List<Vector3>();
        bool _recording;
        Matrix4x4 _headWorldToLocal;
        float _pathLength;

        void Awake()
        {
            GestureTemplates.AddDefaults(_recognizer);
            if (head == null && Camera.main) head = Camera.main.transform;
            if (trail) { trail.positionCount = 0; trail.useWorldSpace = true; }
        }

        void OnEnable()
        {
            if (wand) { wand.TriggerDown += BeginGesture; wand.TriggerUp += EndGesture; }
        }

        void OnDisable()
        {
            if (wand) { wand.TriggerDown -= BeginGesture; wand.TriggerUp -= EndGesture; }
        }

        bool Allowed()
        {
            if (!Enabled) return false;
            if (canCastAnytime) return true;
            var lesson = Core.LessonManager.Instance;
            return lesson != null && lesson.IsActive(Core.Station.Spells);
        }

        void BeginGesture()
        {
            if (!Allowed() || wand == null) return;
            _recording = true;
            _points.Clear();
            _pathLength = 0f;
            _headWorldToLocal = head.worldToLocalMatrix; // freeze the drawing plane
            _points.Add(wand.tip.position);
            if (trail) trail.positionCount = 0;
        }

        void Update()
        {
            if (!_recording) return;
            Vector3 p = wand.tip.position;
            float d = Vector3.Distance(p, _points[_points.Count - 1]);
            if (d >= minPointSpacing)
            {
                _points.Add(p);
                _pathLength += d;
                if (trail) { trail.positionCount = _points.Count; trail.SetPosition(_points.Count - 1, p); }
            }
        }

        void EndGesture()
        {
            if (!_recording) return;
            _recording = false;
            if (trail) trail.positionCount = 0;

            if (_pathLength < minGestureLength) return; // a click, not a drawing

            // project into the head's frame at the start of the gesture (x right, y up)
            var pts2d = new List<Vector2>(_points.Count);
            foreach (var p in _points)
            {
                Vector3 l = _headWorldToLocal.MultiplyPoint3x4(p);
                pts2d.Add(new Vector2(l.x, l.y));
            }

            var result = _recognizer.Recognize(pts2d);
            bool ok = result.Name != null && result.Score >= scoreThreshold;
            Debug.Log($"[SpellCaster] {result.Name} score={result.Score:0.00} {(ok ? "CAST" : "rejected")}");

            GestureFinished?.Invoke(ok ? result.Name : null, result.Score);
            if (ok) Cast(result.Name);
            else
            {
                wand.Pulse(0.8f, 0.2f);
                if (failSound) AudioSource.PlayClipAtPoint(failSound, wand.tip.position, 0.7f);
            }
        }

        /// Cast a spell by name (used by gestures and by the menu baseline).
        public void Cast(string spellName)
        {
            var def = spells.Find(s => s.name == spellName);
            if (def == null) return;

            Vector3 origin = wand ? wand.tip.position : (head ? head.position : transform.position);
            Vector3 dir = AimTarget ? (AimTarget.position - origin).normalized
                        : wand ? wand.tip.forward
                        : head.forward;

            if (def.projectilePrefab)
            {
                var proj = Instantiate(def.projectilePrefab, origin, Quaternion.LookRotation(dir));
                proj.Launch(def.name, dir * projectileSpeed, def.color);
            }
            if (def.castSound) AudioSource.PlayClipAtPoint(def.castSound, origin, 0.9f);
            wand?.Pulse(0.5f, 0.12f);
            SpellCast?.Invoke(def.name);
        }

        public SpellDefinition GetDefinition(string spellName) => spells.Find(s => s.name == spellName);
    }
}
