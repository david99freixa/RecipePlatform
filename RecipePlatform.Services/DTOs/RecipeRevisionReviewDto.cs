namespace RecipePlatform.Services.DTOs;

public class RecipeRevisionReviewDto
{
    public int RevisionId { get; set; }
    public int RecipeId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }
    public string Description { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;

    public int DurationInMinutes { get; set; }
    public string Difficulty { get; set; } = string.Empty;

    // Dados da nova versão, para análise do administrador
    public List<string> Categories { get; set; } = new();
    public List<RecipeIngredientResponseDto> Ingredients { get; set; } = new();
    public List<RecipeStepResponseDto> Steps { get; set; } = new();
}
