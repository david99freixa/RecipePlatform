namespace RecipePlatform.Services.Interfaces;

public interface IRatingService
{
    // Guarda uma avaliação de 1 a 5 numa receita
    int Create(int recipeId, int userId, int value);
}
