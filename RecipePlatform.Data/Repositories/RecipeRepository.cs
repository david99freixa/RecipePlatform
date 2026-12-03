using Microsoft.EntityFrameworkCore;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;

namespace RecipePlatform.Data.Repositories;

public class RecipeRepository : IRecipeRepository
{
    private readonly ApplicationContext _context;

    public RecipeRepository(ApplicationContext context)
    {
        _context = context;
    }

    public List<Recipe> GetAll()
    {
        return _context.Recipes.ToList();
    }

    public Recipe? GetById(int id)
    {
        return _context.Recipes.Find(id);
    }

    public List<Recipe> GetApproved()
    {
        return _context.Recipes
            .Where(recipe => recipe.Status == Status.Approved)
            .Include(recipe => recipe.Author)
            .AsNoTracking()
            .OrderBy(recipe => recipe.Title)
            .ToList();
    }

    public List<Recipe> GetByAuthorId(int authorId)
    {
        return _context.Recipes
            .Where(recipe => recipe.AuthorId == authorId)

            // Carregar apenas a revisão mais recente
            .Include(recipe => recipe.Revisions
                .OrderByDescending(revision => revision.Id)
                .Take(1))

            .AsNoTracking()
            .ToList();
    }

    public Recipe? GetApprovedByIdWithDetails(int id)
    {
        return _context.Recipes
            .Where(recipe => recipe.Id == id && recipe.Status == Status.Approved)
            .Include(recipe => recipe.Author)
            .Include(recipe => recipe.Categories)
            .Include(recipe => recipe.RecipeIngredients)
                .ThenInclude(ri => ri.Ingredient)
            .Include(recipe => recipe.Steps)
            .Include(recipe => recipe.Comments)
                .ThenInclude(review => review.User)
            .Include(recipe => recipe.Ratings)
            .AsSplitQuery()   
            .AsNoTracking()
            .SingleOrDefault();
    }   

    public void Create(Recipe recipe)
    {
        _context.Recipes.Add(recipe);
    }

    public Recipe Update(Recipe recipe)
    {
        _context.Recipes.Update(recipe);
        return recipe;
    }

    // Eliminar uma receita e os seus dados dependentes
    public Recipe? Delete(int id)
    {
        var recipe = _context.Recipes.Find(id);

        if (recipe == null)
        {
            return null;
        }

        // Obter os IDs das revisões da receita
        var revisionIds = _context.RecipeRevisions
            .Where(revision => revision.RecipeId == id)
            .Select(revision => revision.Id)
            .ToList();

        // Eliminar os dados associados às revisões
        _context.RecipeRevisionCategories.RemoveRange(
            _context.RecipeRevisionCategories
                .Where(item => revisionIds.Contains(
                    item.RecipeRevisionId))
                .ToList());

        _context.RecipeRevisionIngredients.RemoveRange(
            _context.RecipeRevisionIngredients
                .Where(item => revisionIds.Contains(
                    item.RecipeRevisionId))
                .ToList());

        _context.RecipeRevisionSteps.RemoveRange(
            _context.RecipeRevisionSteps
                .Where(item => revisionIds.Contains(
                    item.RecipeRevisionId))
                .ToList());

        // Eliminar as revisões
        _context.RecipeRevisions.RemoveRange(
            _context.RecipeRevisions
                .Where(item => item.RecipeId == id)
                .ToList());

        // Eliminar os comentários
        _context.Comments.RemoveRange(
            _context.Comments
                .Where(item => item.RecipeId == id)
                .ToList());

        // Eliminar as avaliações
        _context.Ratings.RemoveRange(
            _context.Ratings
                .Where(item => item.RecipeId == id)
                .ToList());

        // Eliminar as associações aos favoritos
        _context.Favorites.RemoveRange(
            _context.Favorites
                .Where(item => item.RecipeId == id)
                .ToList());

        // Eliminar as associações aos ingredientes
        _context.RecipeIngredients.RemoveRange(
            _context.RecipeIngredients
                .Where(item => item.RecipeId == id)
                .ToList());

        // Eliminar os passos
        _context.Steps.RemoveRange(
            _context.Steps
                .Where(item => item.RecipeId == id)
                .ToList());

        // Finalmente, eliminar a receita
        _context.Recipes.Remove(recipe);

        return recipe;
    }

    public List<Recipe> GetPending()
    {
        // Consulta receitas que aguardam aprovação
        return _context.Recipes
            .Where(recipe => recipe.Status == Status.Pending)
            .Include(recipe => recipe.Author)
            .Include(recipe => recipe.Categories)
            .Include(recipe => recipe.RecipeIngredients)
                .ThenInclude(item => item.Ingredient)
            .Include(recipe => recipe.Steps)
            .AsSplitQuery()
            .AsNoTracking()
            .OrderBy(recipe => recipe.Id)
            .ToList();
    }

    public Recipe? GetForRevisionApproval(int id)
    {
        // Carregar a receita e as relações que podem ser editadas
        return _context.Recipes
            .Where(recipe => recipe.Id == id)
            .Include(recipe => recipe.Categories)
            .Include(recipe => recipe.RecipeIngredients)
                .ThenInclude(item => item.Ingredient)
            .Include(recipe => recipe.Steps)
            .AsSplitQuery()
            .SingleOrDefault();
    }

    public List<Recipe> SearchApproved(
        string? search,
        string? ingredient,
        int? categoryId,
        Difficulty? difficulty,
        int? maxDurationMinutes)
    {
        // Começar apenas pelas receitas aprovadas
        var query = _context.Recipes
            .AsNoTracking()
            .Where(recipe => recipe.Status == Status.Approved);


        // Pesquisar pelo título, ignorando acentos e maiúsculas
        if (!string.IsNullOrWhiteSpace(search))
        {
            string text = search.Trim();

            query = query.Where(recipe =>
                EF.Functions.Collate(
                    recipe.Title,
                    "Latin1_General_100_CI_AI"
                ).Contains(text));
        }


        // Pesquisar ingredientes sem distinguir acentos ou maiúsculas
        if (!string.IsNullOrWhiteSpace(ingredient))
        {
            string ingredientText = ingredient.Trim();

            query = query.Where(recipe =>
                recipe.RecipeIngredients.Any(ri =>
                    EF.Functions.Collate(
                        ri.Ingredient.Title,
                        "Latin1_General_100_CI_AI"
                    ).Contains(ingredientText)));
        }

        // Filtrar pela categoria escolhida
        if (categoryId.HasValue)
        {
            query = query.Where(recipe =>
                recipe.Categories.Any(category =>
                    category.Id == categoryId.Value));
        }

        // Filtrar pela dificuldade
        if (difficulty.HasValue)
        {
            query = query.Where(recipe =>
                recipe.Difficulty == difficulty.Value);
        }

        // Filtrar pela duração máxima
        if (maxDurationMinutes.HasValue)
        {
            query = query.Where(recipe =>
                recipe.DurationInMinutes <= maxDurationMinutes.Value);
        }

        // Executar a consulta e incluir os autores
        return query
            .Include(recipe => recipe.Author)
            .OrderBy(recipe => recipe.Title)
            .ToList();
    }


    // Carregar uma receita do autor, incluindo os seus detalhes
    public Recipe? GetByAuthorIdWithDetails(int recipeId, int authorId)
    {
        return _context.Recipes
            .Where(recipe =>
                recipe.Id == recipeId &&
                recipe.AuthorId == authorId)
            .Include(recipe => recipe.Author)
            .Include(recipe => recipe.Categories)
            .Include(recipe => recipe.RecipeIngredients)
                .ThenInclude(item => item.Ingredient)
            .Include(recipe => recipe.Steps)
            .Include(recipe => recipe.Comments)
                .ThenInclude(comment => comment.User)
            .Include(recipe => recipe.Ratings)
            .AsSplitQuery()
            .AsNoTracking()
            .SingleOrDefault();
    }

    // Consultar todas as receitas, independentemente do estado
    public List<Recipe> GetAllForAdmin()
    {
        return _context.Recipes
            .Include(recipe => recipe.Author)
            .AsNoTracking()
            .OrderByDescending(recipe => recipe.Id)
            .ToList();
    }

    // Verificar se a receita tem uma revisão pendente
    public bool HasPendingRevision(int recipeId)
    {
        return _context.RecipeRevisions.Any(revision =>
            revision.RecipeId == recipeId &&
            revision.Status == Status.Pending);
    }

    // Remover associações de ingredientes da receita
    public void RemoveIngredients(
        IEnumerable<RecipeIngredient> ingredients)
    {
        _context.RecipeIngredients.RemoveRange(ingredients);
    }

    // Remover os passos de preparação
    public void RemoveSteps(IEnumerable<Step> steps)
    {
        _context.Steps.RemoveRange(steps);
    }
}
