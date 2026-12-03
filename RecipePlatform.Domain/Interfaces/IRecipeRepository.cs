using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;

namespace RecipePlatform.Domain.Interfaces;

public interface IRecipeRepository : IRepository<Recipe>
{
    List<Recipe> GetApproved();

    List<Recipe> GetByAuthorId(int authorId);

    Recipe? GetApprovedByIdWithDetails(int id);

    // Consulta receitas pendentes para análise do administrador
    List<Recipe> GetPending();

    // Carrega a receita e as relações que podem ser editadas
    Recipe? GetForRevisionApproval(int id);


    // Pesquisar receitas aprovadas usando filtros opcionais
    List<Recipe> SearchApproved(
        string? search,
        string? ingredient,
        int? categoryId,
        Difficulty? difficulty,
        int? maxDurationMinutes);


    // Consultar os detalhes de uma receita do próprio autor
    Recipe? GetByAuthorIdWithDetails(int recipeId, int authorId);

    // Consultar todas as receitas para administração
    List<Recipe> GetAllForAdmin();

    // Verificar se existe uma revisão pendente
    bool HasPendingRevision(int recipeId);

    // Remover associações de ingredientes
    void RemoveIngredients(IEnumerable<RecipeIngredient> ingredients);

    // Remover passos de preparação
    void RemoveSteps(IEnumerable<Step> steps);

}
