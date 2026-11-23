using RecipePlatform.Domain.Entities;
using RecipePlatform.Services.DTOs;

namespace RecipePlatform.Services.Interfaces;

public interface IRecipeRevisionService
{
    // Submete uma nova versão de uma receita para aprovação
    int Submit(int recipeId, int authorId, SubmitRecipeDto dto);

    // Consultar as edições pendentes
    List<RecipeRevision> GetPending();

    // Aprovar uma edição
    bool Approve(int revisionId);

    // Rejeitar uma edição
    bool Reject(int revisionId, string? reason);

}
