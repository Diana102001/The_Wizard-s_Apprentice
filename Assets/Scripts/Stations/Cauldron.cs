using UnityEngine;
using WizardsApprentice.Interaction;
using WizardsApprentice.Lesson;

namespace WizardsApprentice.Stations
{
    /// <summary>
    /// Potion station. Recipe: ingredient A, ingredient B, stir 3 times, ingredient C.
    /// - Ingredients are detected by the trigger collider of the cauldron when RELEASED inside it.
    /// - A wrong ingredient (wrong order) = error +1, smoke, error sound, strong haptic; it goes back to its stand.
    /// - Stirring: the wand tip must circle inside the cauldron; one turn = 360 degrees of accumulated angle.
    /// Put it on the cauldron object with a trigger Collider covering the liquid.
    /// </summary>
    public class Cauldron : MonoBehaviour
    {
        enum Stage { AddA, AddB, Stir, AddC, Done }

        [SerializeField] Wand wand;
        [Tooltip("Centre of the liquid surface. Leave empty to use this transform.")]
        [SerializeField] Transform stirCenter;
        [SerializeField] float stirRadius = 0.25f;
        [SerializeField] float stirDepth = 0.15f;
        [SerializeField] float stirHeight = 0.2f;
        [SerializeField] int stirTurnsRequired = 3;

        [Header("Feedback")]
        [SerializeField] Renderer liquid;
        [SerializeField] Color[] liquidColors = { new Color(0.2f, 0.4f, 1f), new Color(0.6f, 0.2f, 0.9f), new Color(0.9f, 0.5f, 0.1f), new Color(0.2f, 1f, 0.5f) };
        [SerializeField] ParticleSystem errorSmoke;
        [SerializeField] ParticleSystem successBubbles;
        [SerializeField] AudioSource bubbleSound;
        [SerializeField] AudioSource errorSound;
        [SerializeField] AudioSource stirSound;
        [SerializeField] Transform liquidSwirl;   // optional, spun while stirring

        Stage stage = Stage.AddA;
        float accumulatedAngle;
        float lastAngle;
        bool tipWasInside;
        int turnsDone;
        Ingredient[] ingredients;

        static readonly string[] Hints =
        {
            "Potion brewing\nAdd ingredient A (red) to the cauldron.",
            "Potion brewing\nNow add ingredient B (green).",
            "Potion brewing\nStir with your wand: 0/{0}",
            "Potion brewing\nLast one: add ingredient C (yellow).",
            ""
        };

        Transform Center => stirCenter != null ? stirCenter : transform;

        void Start()
        {
            if (wand == null) wand = FindFirstObjectByType<Wand>();
            ingredients = FindObjectsByType<Ingredient>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            SetLiquid(0);
            if (LessonManager.Instance != null)
            {
                LessonManager.Instance.LessonRestarted += ResetStation;
                LessonManager.Instance.StepStarted += OnStepStarted;
            }
        }

        void OnDestroy()
        {
            if (LessonManager.Instance == null) return;
            LessonManager.Instance.LessonRestarted -= ResetStation;
            LessonManager.Instance.StepStarted -= OnStepStarted;
        }

        void OnStepStarted(LessonStep step)
        {
            if (step == LessonStep.PotionBrewing) { stage = Stage.AddA; ShowStageHint(); }
        }

        void ResetStation()
        {
            stage = Stage.AddA;
            accumulatedAngle = 0f; turnsDone = 0; tipWasInside = false;
            SetLiquid(0);
            if (ingredients != null) foreach (var i in ingredients) if (i != null) i.SendBack();
        }

        void OnTriggerStay(Collider other)
        {
            var lesson = LessonManager.Instance;
            if (lesson == null || lesson.CurrentStep != LessonStep.PotionBrewing) return;
            var ingredient = other.GetComponentInParent<Ingredient>();
            if (ingredient == null || ingredient.IsHeld || !ingredient.gameObject.activeSelf) return;
            HandleIngredient(ingredient);
        }

        void HandleIngredient(Ingredient ingredient)
        {
            var lesson = LessonManager.Instance;
            string expected = stage == Stage.AddA ? "A" : stage == Stage.AddB ? "B" : stage == Stage.AddC ? "C" : null;

            if (expected != null && ingredient.Id == expected)
            {
                ingredient.Haptic(0.4f, 0.1f);
                ingredient.Consume();
                if (bubbleSound != null) bubbleSound.Play();
                if (successBubbles != null) successBubbles.Play();
                stage++;
                SetLiquid((int)stage);
                if (stage == Stage.Done) { lesson.CompleteStep(LessonStep.PotionBrewing); return; }
                ShowStageHint();
            }
            else
            {
                // wrong ingredient or wrong moment (e.g. before stirring)
                ingredient.Haptic(1f, 0.35f);
                if (errorSmoke != null) errorSmoke.Play();
                if (errorSound != null) errorSound.Play();
                lesson.ReportError(LessonStep.PotionBrewing, $"expected {expected ?? "stir"} got {ingredient.Id}");
                ingredient.SendBack();
            }
        }

        void Update()
        {
            if (stage != Stage.Stir || wand == null || !wand.IsHeld) { tipWasInside = false; return; }

            Vector3 d = wand.Tip.position - Center.position;   // world metres, cauldron assumed upright
            Vector2 flat = new Vector2(d.x, d.z);
            bool inside = flat.magnitude < stirRadius && d.y < stirHeight && d.y > -stirDepth && flat.magnitude > 0.03f;
            if (!inside) { tipWasInside = false; return; }

            float angle = Mathf.Atan2(flat.y, flat.x) * Mathf.Rad2Deg;
            if (tipWasInside)
            {
                accumulatedAngle += Mathf.DeltaAngle(lastAngle, angle);
                if (liquidSwirl != null) liquidSwirl.Rotate(0f, -Mathf.DeltaAngle(lastAngle, angle), 0f);
                int turns = Mathf.FloorToInt(Mathf.Abs(accumulatedAngle) / 360f);
                if (turns > turnsDone)
                {
                    turnsDone = turns;
                    wand.Pulse(0.5f, 0.12f);
                    if (stirSound != null) stirSound.Play();
                    if (turnsDone >= stirTurnsRequired) { stage = Stage.AddC; accumulatedAngle = 0f; ShowStageHint(); }
                    else LessonManager.Instance.ShowHint(string.Format(Hints[(int)Stage.Stir], stirTurnsRequired).Replace("0/", turnsDone + "/"));
                }
            }
            tipWasInside = true;
            lastAngle = angle;
        }

        void ShowStageHint()
        {
            if (LessonManager.Instance == null || stage == Stage.Done) return;
            LessonManager.Instance.ShowHint(string.Format(Hints[(int)stage], stirTurnsRequired));
        }

        void SetLiquid(int colorIndex)
        {
            if (liquid == null || liquidColors.Length == 0) return;
            liquid.material.color = liquidColors[Mathf.Clamp(colorIndex, 0, liquidColors.Length - 1)];
        }
    }
}
