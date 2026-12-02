namespace RecipePlatform.Services.DTOs;

public class IngredientDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public bool IsValidated { get; set; }
}