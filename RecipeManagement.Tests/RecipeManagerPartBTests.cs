using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RecipeManagement.Core;
using Xunit;

namespace RecipeManagement.Tests;

public sealed class RecipeManagerPartBTests
{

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

        Assert.Equal(4, manager.SearchByTitle("   ").Count);
    }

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
        manager.AddSavedRecipe(20);

        Assert.Equal(new[] { 10, 20 }, manager.GetSavedRecipes());
        Assert.Equal(2, manager.GetSavedRecipes().Count);
    }

    [Fact]
    public void PartBFeatures_WorkTogetherWithThePartACatalogue()
    {
        var manager = CreateManager();

        IReadOnlyList<Recipe> matches = manager.SearchByTitle("beef");
        Assert.Equal(2, matches.Count);

        IReadOnlyList<Recipe> top = manager.GetHighestProteinRecipes(1);
        Assert.Single(top);
        Assert.Equal(10, top[0].Id);

        Assert.True(manager.AddSavedRecipe(top[0].Id));
        Assert.True(manager.IsRecipeSaved(10));
        Assert.Single(manager.GetSavedRecipes());
        Assert.True(manager.RemoveSavedRecipe(10));
        Assert.False(manager.IsRecipeSaved(10));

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

    [Fact]
    public void SearchByIngredient_RecipeWithNoIngredients_IsSkippedWithoutThrowing()
    {
        var manager = new RecipeManager(new[]
        {
            new Recipe
            {
                Id = 1,
                Title = "Toast",
                Ingredients = new(),
                Instructions = new() { "Toast the bread" }
            },
            new Recipe
            {
                Id = 2,
                Title = "Tomato Salad",
                Ingredients = new() { "2 tomatoes" },
                Instructions = new() { "Chop the tomatoes" }
            }
        });

        IReadOnlyList<Recipe> results = manager.SearchByIngredient("tomato");

        Assert.Single(results);
        Assert.Equal(2, results[0].Id);
        Assert.Empty(manager.SearchByIngredient("bread"));
    }

    [Fact]
    public void GetHighestProteinRecipes_EqualProteinValues_KeepBothAndHonourTheCount()
    {
        var manager = new RecipeManager(new[]
        {
            new Recipe
            {
                Id = 1,
                Title = "Tuna Salad",
                Nutrition = new NutritionInfo { ProteinG = 30.0 }
            },
            new Recipe
            {
                Id = 2,
                Title = "Turkey Wrap",
                Nutrition = new NutritionInfo { ProteinG = 30.0 }
            }
        });

        IReadOnlyList<Recipe> both = manager.GetHighestProteinRecipes(2);
        Assert.Equal(2, both.Count);
        Assert.All(both, r => Assert.Equal(30.0, r.Nutrition?.ProteinG));

        IReadOnlyList<Recipe> one = manager.GetHighestProteinRecipes(1);
        Assert.Single(one);
        Assert.Equal(30.0, one[0].Nutrition?.ProteinG);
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
