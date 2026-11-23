using RecipePlatform.Domain.Entities;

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

}
