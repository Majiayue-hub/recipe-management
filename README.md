# Recipe Management System - Part B

Extends the Part A recipe manager with LINQ search, a protein report and a
saved-recipe feature. The Application menu, the JSON loader and the recipe
models are supplied; `RecipeManager` in Core holds the implementation.

## Project structure

```
RecipeManagement.sln
RecipeManagement.Application/   console menu (options labelled PartA / PartB)
RecipeManagement.Core/          models, RecipeLoader, IRecipeManager, RecipeManager
RecipeManagement.Tests/         Part A and Part B xUnit tests
data/recipes.json               670-recipe data set
Design.md                       saved-recipe collection choice and complexity
```

Application references Core; Tests references Core. Core references neither.

## Requirements

- .NET SDK 10.0 (the projects target `net10.0`)

## Build and test

Run from the repository root:

```bash
dotnet build
dotnet test
```

`dotnet test` runs every Part A and Part B test.

## Run the application

```bash
dotnet run --project RecipeManagement.Application -- data/recipes.json
```

The console menu opens with the loaded catalogue. Options 1-14 are the Part A
features (catalogue, shopping list, cooking plan, instruction queue); options
15-21 are the Part B features (title search, ingredient search, protein report,
saved recipes). If the data file cannot be found, the application starts with an
empty catalogue so the menu can still be demonstrated.

## Data structures used

| Feature | Collection |
| --- | --- |
| Recipe catalogue | `Dictionary<int, Recipe>` |
| Shopping list | `List<string>` |
| Cooking plan | `LinkedList<int>` |
| Recently removed recipes | `Stack<int>` |
| Cooking instructions | `Queue<string>` |
| Saved / favourite recipes | `HashSet<int>` (Part B choice) |

See `Design.md` for why the saved-recipe collection was chosen and the expected
operation costs.

## Git

The repository history records the work in steps (scaffold, Part A
implementation, Part A tests, design notes, Part B work). Build output
(`bin/`, `obj/`) and test results are ignored by `.gitignore`.