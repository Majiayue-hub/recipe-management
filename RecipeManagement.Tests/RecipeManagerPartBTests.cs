using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RecipeManagement.Core;
using Xunit;

namespace RecipeManagement.Tests;

/// <summary>
/// Part B tests: LINQ title search, LINQ ingredient search, the highest-protein
/// report, the saved-recipe collection and an integrated Part B workflow.
/// </summary>
public sealed class RecipeManagerPartBTests
{
    // ------------------------------------------------------------------
    // B1 - title search
    // ------------------------------------------------------------------

    [Fact]
    public void SearchByTitle_PartialText_MatchesEveryRecipeContainingIt()
    {
        var manager = CreateManager();

        IReadOnlyList<Recipe> results = manager.SearchByTitle("beef");

        Assert.Equal(new[] { 10, 30 }, results.Select(r => r.Id));
    }

    [Fact]
    public void SearchByTitle_IsCaseInsensitive()
    {
        var manager = CreateManager();

        Assert.Equal(2, manager.SearchByTitle("BEEF").Count);
        Assert.Equal(2, manager.SearchByTitle("Beef").Count);
    }

    [Fact]
    public void SearchByTitle_MatchesInsideAWord()
    {
        var manager = CreateManager();

        IReadOnlyList<Recipe> results = manager.SearchByTitle("nood");

        Assert.Single(results);
        Assert.Equal(10, results[0].Id);
    }

    [Fact]
    public void SearchByTitle_NoMatch_ReturnsEmptyList()
    {
        var manager = CreateManager();
        Assert.Empty(manager.SearchByTitle("lasagne"));
    }

    [Fact]
    public void SearchByTitle_BlankText_ReturnsWholeCatalogue()
    {
        var manager = CreateManager();

        // The specification allows a blank search to return all recipes.
        Assert.Equal(4, manager.SearchByTitle("   ").Count);
    }

    // ------------------------------------------------------------------
    // B2 - ingredient search
    // ------------------------------------------------------------------

    [Fact]
    public void SearchByIngredient_MatchesIngredientStrings()
    {
        var manager = CreateManager();

        IReadOnlyList<Recipe> results = manager.SearchByIngredient("tomato");

        Assert.Equal(new[] { 10, 30 }, results.Select(r => r.Id));
    }

    [Fact]
    public void SearchByIngredient_IsCaseInsensitive()
    {
        var manager = CreateManager();
        Assert.Equal(2, manager.SearchByIngredient("TOMATO").Count);
    }

    [Fact]
    public void SearchByIngredient_RecipeWithSeveralMatchingIngredients_IsReturnedOnce()
    {
        // Recipe 10 contains both "beef mince" and "beef stock".
        var manager = CreateManager();

        IReadOnlyList<Recipe> results = manager.SearchByIngredient("beef");

        Assert.Equal(2, results.Count);
        Assert.Single(results, r => r.Id == 10);
    }

    [Fact]
    public void SearchByIngredient_NoMatch_ReturnsEmptyList()
    {
        var manager = CreateManager();
        Assert.Empty(manager.SearchByIngredient("saffron"));
    }

    [Fact]
    public void SearchByIngredient_BlankText_ReturnsWholeCatalogue()
    {
        var manager = CreateManager();
        Assert.Equal(4, manager.SearchByIngredient(string.Empty).Count);
    }

    // ------------------------------------------------------------------
    // B3 - highest-protein report
    // ------------------------------------------------------------------

    [Fact]
    public void GetHighestProteinRecipes_ReturnsRequestedNumberInDescendingOrder()
    {
        var manager = CreateManager();

        IReadOnlyList<Recipe> report = manager.GetHighestProteinRecipes(2);

        Assert.Equal(new[] { 10, 20 }, report.Select(r => r.Id));
        Assert.Equal(35.8, report[0].Nutrition?.ProteinG);
        Assert.Equal(28.5, report[1].Nutrition?.ProteinG);
    }

    [Fact]
    public void GetHighestProteinRecipes_ExcludesRecipesWithoutProteinData()
    {
        var manager = CreateManager();

        // Only recipes 10 and 20 carry a protein value; 30 has no nutrition
        // object at all and 40 has one with an empty protein field.
        IReadOnlyList<Recipe> report = manager.GetHighestProteinRecipes(10);

        Assert.Equal(2, report.Count);
        Assert.DoesNotContain(report, r => r.Id == 30);
        Assert.DoesNotContain(report, r => r.Id == 40);
    }

    [Fact]
    public void GetHighestProteinRecipes_CountAboveAvailable_ReturnsWhatExists()
    {
        var manager = CreateManager();
        Assert.Equal(2, manager.GetHighestProteinRecipes(99).Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void GetHighestProteinRecipes_ZeroOrNegativeCount_ReturnsEmpty(int count)
    {
        var manager = CreateManager();
        Assert.Empty(manager.GetHighestProteinRecipes(count));
    }

    // ------------------------------------------------------------------
    // B4 - saved recipe collection (add / duplicate / remove / check)
    // ------------------------------------------------------------------

    [Fact]
    public void SavedRecipes_RejectUnknownRecipeId()
    {
        var manager = CreateManager();

        Assert.False(manager.AddSavedRecipe(999));
        Assert.Empty(manager.GetSavedRecipes());
        Assert.False(manager.IsRecipeSaved(999));
    }

    [Fact]
    public void RemoveSavedRecipe_WhenNotSaved_ReturnsFalse()
    {
        var manager = CreateManager();
        Assert.False(manager.RemoveSavedRecipe(10));
    }

    [Fact]
    public void SavedRecipes_AreReportedOncePerRecipe()
    {
        var manager = CreateManager();
        manager.AddSavedRecipe(20);
        manager.AddSavedRecipe(10);
        manager.AddSavedRecipe(20);   // duplicate, ignored

        Assert.Equal(new[] { 10, 20 }, manager.GetSavedRecipes());
        Assert.Equal(2, manager.GetSavedRecipes().Count);
    }

    // ------------------------------------------------------------------
    // B5 - integrated Part B workflow
    // ------------------------------------------------------------------

    [Fact]
    public void PartBFeatures_WorkTogetherWithThePartACatalogue()
    {
        var manager = CreateManager();

        // Search the catalogue.
        IReadOnlyList<Recipe> matches = manager.SearchByTitle("beef");
        Assert.Equal(2, matches.Count);

        // Run the report on the same catalogue.
        IReadOnlyList<Recipe> top = manager.GetHighestProteinRecipes(1);
        Assert.Single(top);
        Assert.Equal(10, top[0].Id);

        // Save the best match, confirm it, then remove it again.
        Assert.True(manager.AddSavedRecipe(top[0].Id));
        Assert.True(manager.IsRecipeSaved(10));
        Assert.Single(manager.GetSavedRecipes());
        Assert.True(manager.RemoveSavedRecipe(10));
        Assert.False(manager.IsRecipeSaved(10));

        // The Part A behaviour still works on the same instance.
        Assert.Equal(4, manager.AddIngredientsToShoppingList(10));
        Assert.Equal(4, manager.ShoppingItemCount);
        Assert.True(manager.AddRecipeToCookingPlan(10));
        Assert.True(manager.StartCooking(10));
        Assert.Equal("Boil water", manager.CompleteNextInstruction());
    }

    [Fact]
    public void SearchAndReport_RunOnACatalogueLoadedFromJson()
    {
        string path = Path.Combine(Path.GetTempPath(), $"recipes-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, """
            {
              "recipes": [
                {
                  "id": 1,
                  "title": "Beef Noodles",
                  "ingredients": ["500 g beef mince", "2 tomatoes"],
                  "instructions": ["Boil water"],
                  "nutrition": { "protein_g": 35.8 }
                },
                {
                  "id": 2,
                  "title": "Chicken Curry",
                  "ingredients": ["400 g chicken thigh"],
                  "instructions": ["Brown the chicken"],
                  "nutrition": { "protein_g": 28.5 }
                }
              ]
            }
            """);

        try
        {
            IReadOnlyList<Recipe> loaded = RecipeLoader.Load(path);
            var manager = new RecipeManager(loaded);

            Assert.Single(manager.SearchByTitle("noodle"));
            Assert.Single(manager.SearchByIngredient("chicken"));
            Assert.Equal(1, manager.GetHighestProteinRecipes(1)[0].Id);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static RecipeManager CreateManager()
    {
        return new RecipeManager(new[]
        {
            new Recipe
            {
                Id = 10,
                Title = "Beef Noodles",
                Ingredients = new() { "500 g beef mince", "2 tomatoes", "1 onion", "200 ml beef stock" },
                Instructions = new() { "Boil water", "Fry the beef" },
                Nutrition = new NutritionInfo { ProteinG = 35.8, CaloriesKcal = 640 }
            },
            new Recipe
            {
                Id = 20,
                Title = "Chicken Curry",
                Ingredients = new() { "400 g chicken thigh", "1 can coconut milk" },
                Instructions = new() { "Brown the chicken" },
                Nutrition = new NutritionInfo { ProteinG = 28.5, CaloriesKcal = 720 }
            },
            new Recipe
            {
                Id = 30,
                Title = "Beef and Tomato Soup",
                Ingredients = new() { "4 tomatoes", "1 onion", "1 L beef stock" },
                Instructions = new() { "Simmer everything" },
                Nutrition = null
            },
            new Recipe
            {
                Id = 40,
                Title = "Omelette",
                Ingredients = new() { "3 eggs", "50 g cheese" },
                Instructions = new() { "Beat the eggs" },
                Nutrition = new NutritionInfo { ProteinG = null, CaloriesKcal = 300 }
            }
        });
    }
}