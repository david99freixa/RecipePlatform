using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;

namespace RecipePlatform.Services;

public class RecipeService : IRecipeService
{
    private readonly IRepository<Category> _categoryRepository;
    private readonly IRepository<Ingredient> _ingredientRepository;
    private readonly IRecipeRepository _recipeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IUserService _userService;

    public RecipeService(IRecipeRepository recipeRepository, IRepository<Category> categoryRepository, IRepository<Ingredient> ingredientRepository, IUnitOfWork unitOfWork, IUserService userService)
    {
        _recipeRepository = recipeRepository;
        _categoryRepository = categoryRepository;
        _ingredientRepository = ingredientRepository;
        _unitOfWork = unitOfWork;
        _userService = userService;
    }

    public List<Recipe> GetApproved()
    {
        return _recipeRepository.GetApproved();
    }

    public Recipe? GetApprovedByIdWithDetails(int id)
    {
        if (id <= 0)
        {
            return null;
        }

        return _recipeRepository.GetApprovedByIdWithDetails(id);
    }


    public int SubmitRecipe(SubmitRecipeDto dto, int authorId)
    {
        ArgumentNullException.ThrowIfNull(dto);

        // 1. Confirmar que o autor pode criar receitas
        if (!_userService.CanSubmitRecipe(authorId))
        {
            throw new InvalidOperationException(
                "O utilizador não pode submeter receitas.");
        }

        // 2. Validar os dados principais
        if (string.IsNullOrWhiteSpace(dto.Title) ||
            string.IsNullOrWhiteSpace(dto.Description) ||
            dto.DurationInMinutes <= 0 ||
            !Enum.IsDefined(dto.Difficulty))
        {
            throw new ArgumentException(
                "Os dados principais da receita são inválidos.");
        }

        // 3. Confirmar que existem categorias, ingredientes e passos
        if (dto.CategoryIds == null || dto.CategoryIds.Count == 0 ||
            dto.Ingredients == null || dto.Ingredients.Count == 0 ||
            dto.Steps == null || dto.Steps.Count == 0)
        {
            throw new ArgumentException(
                "A receita precisa de categorias, ingredientes e passos.");
        }

        // 4. Validar os ingredientes introduzidos
        if (dto.Ingredients.Any(item =>
            string.IsNullOrWhiteSpace(item.Name) ||
            item.Name.Trim().Length > 150 ||
            !double.IsFinite(item.Quantity) ||
            item.Quantity <= 0 ||
            !Enum.IsDefined(item.Unit)))
        {
            throw new ArgumentException(
                "Existem ingredientes inválidos.");
        }

        // 5. Impedir ingredientes repetidos na mesma receita
        var ingredientNames = dto.Ingredients
            .Select(item => item.Name.Trim())
            .ToList();

        if (ingredientNames
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count() != ingredientNames.Count)
        {
            throw new ArgumentException(
                "A receita contém ingredientes repetidos.");
        }

        // 6. Impedir categorias repetidas
        if (dto.CategoryIds.Any(id => id <= 0) ||
            dto.CategoryIds.Distinct().Count() != dto.CategoryIds.Count)
        {
            throw new ArgumentException(
                "As categorias são inválidas ou estão repetidas.");
        }

        // 7. Validar a numeração e o conteúdo dos passos
        if (dto.Steps.Any(step =>
            string.IsNullOrWhiteSpace(step.Title) ||
            string.IsNullOrWhiteSpace(step.Description)) ||
            !dto.Steps.Select(step => step.Order)
                .OrderBy(order => order)
                .SequenceEqual(Enumerable.Range(1, dto.Steps.Count)))
        {
            throw new ArgumentException(
                "Os passos devem estar preenchidos e numerados desde 1.");
        }

        // 8. Criar a entidade Recipe a partir do DTO
        var recipe = new Recipe
        {
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            DurationInMinutes = dto.DurationInMinutes,
            Difficulty = dto.Difficulty,
            AuthorId = authorId,
            Status = Status.Pending
        };

        // 9. Associar as categorias existentes
        foreach (var categoryId in dto.CategoryIds)
        {
            var category = _categoryRepository.GetById(categoryId)
                ?? throw new ArgumentException(
                    $"A categoria {categoryId} não existe.");

            recipe.Categories.Add(category);
        }

        // 10. Consultar os ingredientes que já existem na BD
        var existingIngredients = _ingredientRepository.GetAll();

        foreach (var item in dto.Ingredients)
        {
            string name = item.Name.Trim();

            // Procurar um ingrediente com o mesmo nome
            var ingredient = existingIngredients.FirstOrDefault(
                existing => string.Equals(
                    existing.Title,
                    name,
                    StringComparison.OrdinalIgnoreCase));

            // Criar o ingrediente se ainda não existir
            if (ingredient == null)
            {
                ingredient = new Ingredient
                {
                    Title = name
                };

                existingIngredients.Add(ingredient);
            }

            // Associar o ingrediente à receita
            recipe.RecipeIngredients.Add(new RecipeIngredient
            {
                Ingredient = ingredient,
                Quantity = item.Quantity,
                Unit = item.Unit
            });
        }

        // 11. Criar os passos da receita
        foreach (var step in dto.Steps)
        {
            recipe.Steps.Add(new Step
            {
                Title = step.Title.Trim(),
                Description = step.Description.Trim(),
                Order = step.Order
            });
        }

        // 12. Guardar a receita e os ingredientes novos
        _recipeRepository.Create(recipe);
        _unitOfWork.SaveChanges();

        return recipe.Id;
    }



    public List<Recipe> GetPending()
    {
        // Consulta as receitas que aguardam aprovação
        return _recipeRepository.GetPending();
    }

    public bool ApproveRecipe(int id)
    {
        // Carregar a receita com as relações necessárias
        var recipe = _recipeRepository.GetForRevisionApproval(id);

        // Apenas permite aprovar receitas pendentes
        if (recipe == null || recipe.Status != Status.Pending)
        {
            return false;
        }

        // Validar os ingredientes analisados pelo administrador
        foreach (var item in recipe.RecipeIngredients)
        {
            var ingredient = _ingredientRepository.GetById(
                item.IngredientId);

            if (ingredient != null)
            {
                ingredient.IsValidated = true;
            }
        }

        // Atualizar o estado da receita
        recipe.Status = Status.Approved;
        recipe.ReviewedAt = DateTime.UtcNow;
        recipe.RejectionReason = null;

        // Guardar a receita e os ingredientes
        _unitOfWork.SaveChanges();

        return true;
    }

    public bool RejectRecipe(int id, string? reason)
    {
        // Procura a receita pelo ID
        var recipe = _recipeRepository.GetById(id);

        // Apenas permite rejeitar receitas pendentes
        if (recipe == null || recipe.Status != Status.Pending)
        {
            return false;
        }

        // Regista a rejeição e o motivo, caso exista
        recipe.Status = Status.Rejected;
        recipe.ReviewedAt = DateTime.UtcNow;

        recipe.RejectionReason = string.IsNullOrWhiteSpace(reason)
            ? null
            : reason.Trim();

        // Guarda as alterações no SQL Server
        _unitOfWork.SaveChanges();

        return true;
    }


    public List<Recipe> SearchApproved(RecipeSearchDto filters)
    {
        // Validar os valores recebidos da API
        if (filters.CategoryId is <= 0 ||
            filters.MaxDurationMinutes is <= 0)
        {
            throw new ArgumentException(
                "A categoria e a duração devem ser positivas.");
        }

        if (filters.Difficulty.HasValue &&
            !Enum.IsDefined(filters.Difficulty.Value))
        {
            throw new ArgumentException(
                "A dificuldade indicada é inválida.");
        }

        // Evitar textos de pesquisa demasiado longos
        if (filters.Search?.Length > 100 ||
            filters.Ingredient?.Length > 100)
        {
            throw new ArgumentException(
                "O texto de pesquisa é demasiado longo.");
        }

        // Pedir ao Repository as receitas que cumprem os filtros
        return _recipeRepository.SearchApproved(
            filters.Search,
            filters.Ingredient,
            filters.CategoryId,
            filters.Difficulty,
            filters.MaxDurationMinutes);
    }

    public List<Category> GetCategories()
    {
        // Devolver as categorias para os filtros do Angular
        return _categoryRepository.GetAll()
            .OrderBy(category => category.Title)
            .ToList();
    }

    // Obter todas as receitas criadas por um utilizador
    public List<Recipe> GetMyRecipes(int authorId)
    {
        return _recipeRepository
            .GetByAuthorId(authorId)
            .OrderByDescending(recipe => recipe.Id)
            .ToList();
    }


    // Obter os detalhes de uma receita do próprio autor
    public Recipe? GetMyRecipeByIdWithDetails(int recipeId, int authorId)
    {
        if (recipeId <= 0 || authorId <= 0)
        {
            return null;
        }

        return _recipeRepository.GetByAuthorIdWithDetails(
            recipeId, authorId);
    }


}

