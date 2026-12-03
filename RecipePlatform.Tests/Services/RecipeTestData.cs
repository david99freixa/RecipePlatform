using RecipePlatform.Domain.Enums;
using RecipePlatform.Services.DTOs;

namespace RecipePlatform.Tests.Services;

// Dados fictícios reutilizados pelos testes de receitas e revisões.
internal static class RecipeTestData
{
    internal static SubmitRecipeDto ValidDto() => new()
    {
        Title = "Receita de teste", Description = "Preparação de teste",
        DurationInMinutes = 15, Difficulty = Difficulty.Easy,
        CategoryIds = new() { 1 },
        Ingredients = new() { new() { Name = "Ovos", Quantity = 2, Unit = IngredientUnit.Units } },
        Steps = new() { new() { Title = "Preparar", Description = "Misturar", Order = 1 } }
    };
}
