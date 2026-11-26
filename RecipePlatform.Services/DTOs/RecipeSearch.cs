using RecipePlatform.Domain.Enums;

namespace RecipePlatform.Services.DTOs;

public class RecipeSearchDto
{
    // Pesquisa pelo título, descrição ou preparação
    public string? Search { get; set; }

    // Pesquisa pelo nome de um ingrediente
    public string? Ingredient { get; set; }

    // Categoria selecionada pelo utilizador
    public int? CategoryId { get; set; }

    // Dificuldade: Easy, Medium ou Hard
    public Difficulty? Difficulty { get; set; }

    // Duração máxima em minutos
    public int? MaxDurationMinutes { get; set; }
}
