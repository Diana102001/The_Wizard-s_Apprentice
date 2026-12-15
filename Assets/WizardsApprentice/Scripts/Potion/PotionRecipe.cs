// A recipe asset: Create > Wizard's Apprentice > Potion Recipe.
// Each step is either "add ingredient X" or "stir N turns".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WizardsApprentice.Potion
{
    public enum StepType { AddIngredient, Stir }

    [Serializable]
    public class RecipeStep
    {
        public StepType type = StepType.AddIngredient;
        [Tooltip("Must match Ingredient.ingredientId (for AddIngredient steps)")]
        public string ingredientId;
        [Min(1)] public int stirTurns = 3;
        [Tooltip("Text shown in the book for this step")]
        public string instruction;
        [Tooltip("Colour of the liquid after this step is done")]
        public Color liquidColorAfter = Color.white;
    }

    [CreateAssetMenu(menuName = "Wizard's Apprentice/Potion Recipe", fileName = "PotionRecipe")]
    public class PotionRecipe : ScriptableObject
    {
        public string potionName = "Potion of Focus";
        public Color startLiquidColor = new Color(0.2f, 0.35f, 0.6f);
        public List<RecipeStep> steps = new List<RecipeStep>
        {
            new RecipeStep { type = StepType.AddIngredient, ingredientId = "moonleaf",   instruction = "Add the <b>moonleaf</b> (green leaf).",        liquidColorAfter = new Color(0.2f, 0.6f, 0.35f) },
            new RecipeStep { type = StepType.AddIngredient, ingredientId = "dragonroot", instruction = "Add the <b>dragon root</b> (red root).",        liquidColorAfter = new Color(0.6f, 0.3f, 0.2f) },
            new RecipeStep { type = StepType.Stir,          stirTurns = 3,               instruction = "Stir with your wand: <b>3 turns</b> inside the cauldron.", liquidColorAfter = new Color(0.5f, 0.2f, 0.6f) },
            new RecipeStep { type = StepType.AddIngredient, ingredientId = "starsalt",   instruction = "Add the <b>star salt</b> (blue bottle).",      liquidColorAfter = new Color(1f, 0.8f, 0.25f) },
        };
    }
}
