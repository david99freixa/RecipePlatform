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

    public Recipe? Delete(int id)
    {
        var recipe = _context.Recipes.Find(id);
        if (recipe == null)
        {
            return null;
        }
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
        // Carregar a receita pública com as relações a atualizar
        return _context.Recipes
            .Where(recipe => recipe.Id == id)
            .Include(recipe => recipe.Categories)
            .Include(recipe => recipe.RecipeIngredients)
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



}
