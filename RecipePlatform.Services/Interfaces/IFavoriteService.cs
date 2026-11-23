using RecipePlatform.Services.DTOs;

namespace RecipePlatform.Services.Interfaces;

public interface IFavoriteService
{
    // Adicionar uma receita aos favoritos
    int Add(int recipeId, int userId);

    // Remover uma receita dos favoritos
    bool Remove(int recipeId, int userId);

    // Consultar as receitas favoritas do utilizador
    List<RecipeSummaryDto> GetMine(int userId);
}
