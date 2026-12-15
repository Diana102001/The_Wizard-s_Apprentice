// The cauldron: a trigger collider over the liquid surface.
// - Checks that ingredients arrive in the recipe order (wrong one = smoke + error, ingredient goes back).
// - Stir steps: counts full turns of the wand tip around the cauldron centre, inside the liquid zone.
// - Changes the liquid colour after each step; plays success effects at the end.
using System.Collections.Generic;
using UnityEngine;
using WizardsApprentice.Core;
using WizardsApprentice.WandSystem;

namespace WizardsApprentice.Potion
{
    [RequireComponent(typeof(Collider))]
    public class Cauldron : MonoBehaviour
    {
        public PotionRecipe recipe;

        [Header("Liquid")]
        public Renderer liquidRenderer;
        [Tooltip("URP Lit uses _BaseColor; Built-in Standard uses _Color")]
        public string colorProperty = "_BaseColor";
        public float colorLerpSpeed = 2f;

        [Header("Stirring")]
        public Wand stirringWand;
        [Tooltip("Centre of the cauldron opening (defaults to this transform)")]
        public Transform center;
        public float stirRadius = 0.35f;
        [Tooltip("Tip must be between these heights relative to the centre")]
        public float stirMinHeight = -0.3f, stirMaxHeight = 0.15f;

        [Header("Feedback")]
        public ParticleSystem splashFx;
        public ParticleSystem wrongSmokeFx;
        public ParticleSystem successFx;
        public ParticleSystem bubblesFx;
        public AudioClip splashSound, wrongSound, successSound;

        int _stepIndex;
        float _stirAngleAccum;
        float _lastStirAngle;
        bool _tipInside;
        int _lastShownTurns = -1;
        Color _targetColor, _currentColor;
        MaterialPropertyBlock _mpb;
        bool _done;
        LessonManager _lesson;
        readonly List<Ingredient> _consumed = new List<Ingredient>();

        RecipeStep CurrentStep => (recipe != null && _stepIndex < recipe.steps.Count) ? recipe.steps[_stepIndex] : null;

        void Start()
        {
            _lesson = LessonManager.Instance;
            if (center == null) center = transform;
            _mpb = new MaterialPropertyBlock();
            _currentColor = _targetColor = recipe ? recipe.startLiquidColor : Color.blue;
            ApplyColor(_currentColor);
            GetComponent<Collider>().isTrigger = true;
            if (_lesson != null) _lesson.StationStarted += OnStationStarted;
        }

        void OnDestroy()
        {
            if (_lesson != null) _lesson.StationStarted -= OnStationStarted;
        }

        void OnStationStarted(Station s)
        {
            if (s != Station.Potion) return;
            ResetPotion();
        }

        public void ResetPotion()
        {
            foreach (var ing in _consumed) ing.ResetIngredient();
            _consumed.Clear();
            _stepIndex = 0;
            _done = false;
            _targetColor = recipe ? recipe.startLiquidColor : Color.blue;
            ResetStir();
            ShowStep();
        }

        void ShowStep()
        {
            if (_lesson == null || recipe == null) return;
            var step = CurrentStep;
            if (step == null) return;
            string body = $"Step {_stepIndex + 1}/{recipe.steps.Count}\n{step.instruction}";
            _lesson.ShowInstruction(recipe.potionName, body);
        }

        // ---------- ingredients ----------
        void OnTriggerEnter(Collider other)
        {
            if (_done || _lesson == null || !_lesson.IsActive(Station.Potion)) return;
            var ing = other.GetComponentInParent<Ingredient>();
            if (ing == null || ing.Consumed) return;

            var step = CurrentStep;
            if (step != null && step.type == StepType.AddIngredient && step.ingredientId == ing.ingredientId)
            {
                Play(splashFx, splashSound);
                ing.Consume();
                _consumed.Add(ing);
                stirringWand?.Pulse(0.3f, 0.1f);
                Advance();
            }
            else
            {
                Play(wrongSmokeFx, wrongSound);
                string expected = step == null ? "-" : step.type == StepType.Stir ? "stir" : step.ingredientId;
                _lesson.ReportError(Station.Potion, $"added {ing.ingredientId}, expected {expected}");
                _lesson.ShowInstruction(recipe.potionName,
                    $"<color=#c0392b>Wrong order!</color> The {ing.displayName} goes back to the shelf.\n\nStep {_stepIndex + 1}/{recipe.steps.Count}\n{step?.instruction}");
                ing.ReturnToShelf();
            }
        }

        // ---------- stirring ----------
        void Update()
        {
            // liquid colour animation
            _currentColor = Color.Lerp(_currentColor, _targetColor, Time.deltaTime * colorLerpSpeed);
            ApplyColor(_currentColor);

            if (_done || _lesson == null || !_lesson.IsActive(Station.Potion)) return;
            var step = CurrentStep;
            if (step == null || step.type != StepType.Stir || stirringWand == null || !stirringWand.IsHeld) { _tipInside = false; return; }

            Vector3 local = stirringWand.tip.position - center.position;
            bool inside = new Vector2(local.x, local.z).magnitude < stirRadius &&
                          local.y > stirMinHeight && local.y < stirMaxHeight;
            if (!inside) { _tipInside = false; return; }

            float angle = Mathf.Atan2(local.z, local.x) * Mathf.Rad2Deg;
            if (!_tipInside) { _tipInside = true; _lastStirAngle = angle; return; }

            _stirAngleAccum += Mathf.DeltaAngle(_lastStirAngle, angle);
            _lastStirAngle = angle;

            int turns = Mathf.FloorToInt(Mathf.Abs(_stirAngleAccum) / 360f);
            if (turns != _lastShownTurns)
            {
                _lastShownTurns = turns;
                if (turns > 0) { stirringWand.Pulse(0.25f, 0.05f); if (bubblesFx) bubblesFx.Play(); }
                _lesson.ShowInstruction(recipe.potionName,
                    $"Step {_stepIndex + 1}/{recipe.steps.Count}\n{step.instruction}\n\nTurns: {Mathf.Min(turns, step.stirTurns)}/{step.stirTurns}");
            }
            if (turns >= step.stirTurns) Advance();
        }

        void ResetStir()
        {
            _stirAngleAccum = 0f;
            _tipInside = false;
            _lastShownTurns = -1;
        }

        // ---------- flow ----------
        void Advance()
        {
            var step = CurrentStep;
            if (step != null) _targetColor = step.liquidColorAfter;
            _stepIndex++;
            ResetStir();

            if (_stepIndex >= recipe.steps.Count)
            {
                _done = true;
                Play(successFx, successSound);
                _lesson.Complete(Station.Potion);
            }
            else ShowStep();
        }

        void ApplyColor(Color c)
        {
            if (liquidRenderer == null) return;
            liquidRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(colorProperty, c);
            liquidRenderer.SetPropertyBlock(_mpb);
        }

        void Play(ParticleSystem fx, AudioClip clip)
        {
            if (fx) fx.Play();
            if (clip) AudioSource.PlayClipAtPoint(clip, transform.position, 0.8f);
        }

        void OnDrawGizmosSelected()
        {
            var c = center ? center : transform;
            Gizmos.color = new Color(0.6f, 0.2f, 1f, 0.5f);
            Gizmos.DrawWireSphere(c.position, stirRadius);
        }
    }
}
