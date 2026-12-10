using System;
using System.Collections.Generic;

namespace Game.Gameplay
{
    public enum StepKind
    {
        TakeIngredient,
        Chop,
        Plate,
        PutInPot,
        Cook,
        Deliver
    }

    /// <summary>
    /// One recipe step. <see cref="Result"/> is the item that exists on the chef's side once the
    /// step is done; progress is derived from these milestones, so theft or burning automatically
    /// moves progress back.
    /// </summary>
    public sealed class RecipeStep
    {
        public StepKind Kind { get; }
        public ItemType Result { get; }
        public string Label { get; }

        public RecipeStep(StepKind kind, ItemType result, string label)
        {
            Kind = kind;
            Result = result;
            Label = label;
        }
    }

    public sealed class Recipe
    {
        public string Id { get; }
        public string DisplayName { get; }
        public int Points { get; }
        public IReadOnlyList<RecipeStep> Steps { get; }

        /// <summary>The dish handed in at the delivery window.</summary>
        public ItemType FinalItem { get; }

        public Recipe(string id, string displayName, int points, IReadOnlyList<RecipeStep> steps)
        {
            if (steps == null || steps.Count < 2) throw new ArgumentException("A recipe needs at least two steps.");
            if (steps[steps.Count - 1].Kind != StepKind.Deliver) throw new ArgumentException("Last step must be Deliver.");
            Id = id;
            DisplayName = displayName;
            Points = points;
            Steps = steps;
            FinalItem = steps[steps.Count - 2].Result;
        }
    }

    public static class RecipeBook
    {
        public static readonly Recipe Salad = new Recipe("salad", "Salata", 10, new[]
        {
            new RecipeStep(StepKind.TakeIngredient, ItemType.Tomato, "Domates al"),
            new RecipeStep(StepKind.Chop, ItemType.ChoppedTomato, "Doğra"),
            new RecipeStep(StepKind.Plate, ItemType.Salad, "Tabağa koy"),
            new RecipeStep(StepKind.Deliver, ItemType.None, "Teslim et")
        });

        public static readonly Recipe Soup = new Recipe("soup", "Çorba", 15, new[]
        {
            new RecipeStep(StepKind.TakeIngredient, ItemType.Potato, "Patates al"),
            new RecipeStep(StepKind.PutInPot, ItemType.CookingSoup, "Tencereye koy"),
            new RecipeStep(StepKind.Cook, ItemType.Soup, "Pişir ve al"),
            new RecipeStep(StepKind.Deliver, ItemType.None, "Teslim et")
        });

        public static readonly IReadOnlyList<Recipe> All = new[] { Salad, Soup };
    }

    public static class RecipeProgress
    {
        /// <summary>
        /// Number of completed steps (0 .. Steps.Count-1) given every item currently on the chef's
        /// side: the held item, station contents and pot contents.
        /// </summary>
        public static int CompletedSteps(Recipe recipe, IEnumerable<ItemType> itemsOnSide)
        {
            if (recipe == null) return 0;
            int best = 0;
            foreach (ItemType item in itemsOnSide)
            {
                if (item == ItemType.None) continue;
                // Deliver (last step) has no milestone item.
                for (int i = recipe.Steps.Count - 2; i >= best; i--)
                {
                    if (recipe.Steps[i].Result == item)
                    {
                        best = i + 1;
                        break;
                    }
                }
            }
            return best;
        }

        /// <summary>0 = nothing done, 1 = only delivery is missing... scaled by total step count.</summary>
        public static float Normalized(Recipe recipe, IEnumerable<ItemType> itemsOnSide)
        {
            if (recipe == null) return 0f;
            return CompletedSteps(recipe, itemsOnSide) / (float)recipe.Steps.Count;
        }

        public static RecipeStep NextStep(Recipe recipe, IEnumerable<ItemType> itemsOnSide)
        {
            if (recipe == null) return null;
            return recipe.Steps[CompletedSteps(recipe, itemsOnSide)];
        }
    }
}
