using Microsoft.EntityFrameworkCore;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;

namespace RecipePlatform.Data.Repositories;

public class RecipeRevisionRepository : IRecipeRevisionRepository
{
    private readonly ApplicationContext _context;

    public RecipeRevisionRepository(ApplicationContext context)
    {
        _context = context;
    }

    public List<RecipeRevision> GetPending()
    {
        // Consultar as edições que aguardam aprovação
        return _context.RecipeRevisions
            .Where(revision => revision.Status == Status.Pending)
            .Include(revision => revision.Recipe)
                .ThenInclude(recipe => recipe.Author)
            .Include(revision => revision.Categories)
                .ThenInclude(item => item.Category)
            .Include(revision => revision.Ingredients)
                .ThenInclude(item => item.Ingredient)
            .Include(revision => revision.Steps)
            .AsSplitQuery()
            .AsNoTracking()
            .OrderBy(revision => revision.Id)
            .ToList();
    }

    public RecipeRevision? GetByIdWithDetails(int id)
    {
        // Carregar uma revisão para o administrador decidir
        // Sem AsNoTracking: vamos modificar o estado da revisão
        return _context.RecipeRevisions
            .Where(revision => revision.Id == id)
            .Include(revision => revision.Ingredients)
            .Include(revision => revision.Categories)
            .Include(revision => revision.Steps)
            .AsSplitQuery()
            .SingleOrDefault();
    }
}
