using RecipePlatform.Domain.Entities;

namespace RecipePlatform.Domain.Interfaces;

public interface IRecipeRevisionRepository
{
    // Consultar todas as revisões pendentes
    List<RecipeRevision> GetPending();

    // Consultar uma revisão com todos os seus detalhes
    RecipeRevision? GetByIdWithDetails(int id);
}
