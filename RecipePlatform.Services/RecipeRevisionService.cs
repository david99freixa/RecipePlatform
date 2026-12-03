using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;

namespace RecipePlatform.Services;

public class RecipeRevisionService : IRecipeRevisionService
{
    private readonly IRecipeRepository _recipeRepository;
    private readonly IRepository<RecipeRevision> _revisionRepository;
    private readonly IRepository<Category> _categoryRepository;
    private readonly IRepository<Ingredient> _ingredientRepository;
    private readonly IUserService _userService;
    private readonly IUnitOfWork _unitOfWork;

    // Repository específico para consultar revisões
    private readonly IRecipeRevisionRepository _reviewRepository;

    // Repositories para atualizar ingredientes e passos da receita
    private readonly IRepository<RecipeIngredient> _recipeIngredientRepository;
    private readonly IRepository<Step> _stepRepository;


    public RecipeRevisionService(
        IRecipeRepository recipeRepository,
        IRepository<RecipeRevision> revisionRepository,
        IRepository<Category> categoryRepository,
        IRepository<Ingredient> ingredientRepository,
        IUserService userService,
        IUnitOfWork unitOfWork,
        IRecipeRevisionRepository reviewRepository,
        IRepository<RecipeIngredient> recipeIngredientRepository,
        IRepository<Step> stepRepository)
    {
        _recipeRepository = recipeRepository;
        _revisionRepository = revisionRepository;
        _categoryRepository = categoryRepository;
        _ingredientRepository = ingredientRepository;
        _userService = userService;
        _unitOfWork = unitOfWork;

        // Dependências para analisar e aplicar as revisões
        _reviewRepository = reviewRepository;
        _recipeIngredientRepository = recipeIngredientRepository;
        _stepRepository = stepRepository;
    }


    public int Submit(
        int recipeId, int authorId, SubmitRecipeDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        // 1. Verificar se o utilizador está autorizado
        if (!_userService.CanSubmitRecipe(authorId))
        {
            throw new UnauthorizedAccessException(
                "O utilizador não pode editar receitas.");
        }

        // 2. Procurar a receita original
        var recipe = _recipeRepository.GetById(recipeId);

        if (recipe == null)
        {
            throw new KeyNotFoundException(
                "Receita não encontrada.");
        }

        // Só o autor pode editar a sua receita
        if (recipe.AuthorId != authorId)
        {
            throw new UnauthorizedAccessException(
                "Não podes editar receitas de outros utilizadores.");
        }

        // Permitir editar receitas aprovadas ou rejeitadas
        if (recipe.Status != Status.Approved &&
            recipe.Status != Status.Rejected)
        {
            throw new InvalidOperationException(
                "Só podes editar receitas aprovadas ou rejeitadas.");
        }

        // 3. Impedir várias revisões pendentes da mesma receita
        bool hasPendingRevision = _revisionRepository.GetAll()
            .Any(revision =>
                revision.RecipeId == recipeId &&
                revision.Status == Status.Pending);

        if (hasPendingRevision)
        {
            throw new InvalidOperationException(
                "Esta receita já tem uma edição pendente.");
        }

        // 4. Validar os dados principais
        if (string.IsNullOrWhiteSpace(dto.Title) ||
            string.IsNullOrWhiteSpace(dto.Description) ||
            dto.DurationInMinutes <= 0 ||
            !Enum.IsDefined(dto.Difficulty))
        {
            throw new ArgumentException(
                "Os dados principais são inválidos.");
        }

        // 5. Verificar as listas obrigatórias
        if (dto.CategoryIds == null || dto.CategoryIds.Count == 0 ||
            dto.Ingredients == null || dto.Ingredients.Count == 0 ||
            dto.Steps == null || dto.Steps.Count == 0)
        {
            throw new ArgumentException(
                "São necessários categorias, ingredientes e passos.");
        }

        // Impedir categorias repetidas ou inválidas
        if (dto.CategoryIds.Any(id => id <= 0) ||
            dto.CategoryIds.Distinct().Count() != dto.CategoryIds.Count)
        {
            throw new ArgumentException(
                "As categorias são inválidas ou repetidas.");
        }

        // 6. Validar os ingredientes escritos pelo utilizador
        if (dto.Ingredients.Any(item =>
            item == null ||
            string.IsNullOrWhiteSpace(item.Name) ||
            item.Name.Trim().Length > 150 ||
            !double.IsFinite(item.Quantity) ||
            item.Quantity <= 0 ||
            !Enum.IsDefined(item.Unit)))
        {
            throw new ArgumentException(
                "Os ingredientes são inválidos.");
        }

        var names = dto.Ingredients
            .Select(item => item.Name.Trim())
            .ToList();

        if (names.Distinct(StringComparer.OrdinalIgnoreCase).Count()
            != names.Count)
        {
            throw new ArgumentException(
                "Existem ingredientes repetidos.");
        }

        // 7. Validar a ordem e conteúdo dos passos
        if (dto.Steps.Any(step =>
            step == null ||
            string.IsNullOrWhiteSpace(step.Title) ||
            string.IsNullOrWhiteSpace(step.Description)) ||
            !dto.Steps.Select(step => step.Order)
                .OrderBy(order => order)
                .SequenceEqual(Enumerable.Range(1, dto.Steps.Count)))
        {
            throw new ArgumentException(
                "Os passos devem estar numerados desde 1.");
        }

        // 8. Mapping: DTO -> entidade RecipeRevision
        // A receita original NÃO é alterada aqui
        var revision = new RecipeRevision
        {
            RecipeId = recipeId,
            Title = dto.Title.Trim(),
            ImageUrl = RecipeImage.Normalize(dto.ImageUrl),
            Description = dto.Description.Trim(),
            DurationInMinutes = dto.DurationInMinutes,
            Difficulty = dto.Difficulty,
            Status = Status.Pending
        };

        // 9. Guardar as categorias da nova versão
        foreach (var categoryId in dto.CategoryIds)
        {
            if (_categoryRepository.GetById(categoryId) == null)
            {
                throw new ArgumentException(
                    $"A categoria {categoryId} não existe.");
            }

            revision.Categories.Add(new RecipeRevisionCategory
            {
                CategoryId = categoryId
            });
        }

        // 10. Reutilizar ingredientes ou criar novos
        var existingIngredients = _ingredientRepository.GetAll();

        foreach (var item in dto.Ingredients)
        {
            string name = item.Name.Trim();

            var ingredient = existingIngredients.FirstOrDefault(
                existing => string.Equals(
                    existing.Title,
                    name,
                    StringComparison.OrdinalIgnoreCase));

            if (ingredient == null)
            {
                ingredient = new Ingredient { Title = name };
                existingIngredients.Add(ingredient);
            }

            revision.Ingredients.Add(new RecipeRevisionIngredient
            {
                Ingredient = ingredient,
                Quantity = item.Quantity,
                Unit = item.Unit
            });
        }

        // 11. Guardar os passos da nova versão
        foreach (var step in dto.Steps)
        {
            revision.Steps.Add(new RecipeRevisionStep
            {
                Title = step.Title.Trim(),
                Description = step.Description.Trim(),
                Order = step.Order
            });
        }

        // 12. Guardar a revisão, sem modificar a receita pública
        _revisionRepository.Create(revision);
        _unitOfWork.SaveChanges();

        return revision.Id;


    }

    public List<RecipeRevision> GetPending()
    {
        // Devolver ao administrador as revisões pendentes
        return _reviewRepository.GetPending();
    }


    public bool Approve(int revisionId)
    {
        // 1. Procurar a revisão e confirmar que está pendente
        var revision = _reviewRepository.GetByIdWithDetails(revisionId);

        if (revision == null || revision.Status != Status.Pending)
            return false;

        // 2. Carregar a receita original com as suas relações
        var recipe = _recipeRepository.GetForRevisionApproval(
            revision.RecipeId);

        // Aprovar revisões de receitas aprovadas ou rejeitadas
        if (recipe == null ||
            (recipe.Status != Status.Approved &&
             recipe.Status != Status.Rejected))
        {
            return false;
        }

        // 3. Atualizar os dados principais da receita
        recipe.Title = revision.Title;
        recipe.ImageUrl = revision.ImageUrl;
        recipe.Description = revision.Description;
        recipe.DurationInMinutes = revision.DurationInMinutes;
        recipe.Difficulty = revision.Difficulty;

        // 4. Atualizar as categorias
        var newCategoryIds = revision.Categories
            .Select(item => item.CategoryId)
            .ToHashSet();

        // Remover apenas categorias que deixaram de ser usadas
        foreach (var category in recipe.Categories.ToList())
        {
            if (!newCategoryIds.Contains(category.Id))
                recipe.Categories.Remove(category);
        }

        // Adicionar categorias novas
        foreach (var categoryId in newCategoryIds)
        {
            if (recipe.Categories.Any(c => c.Id == categoryId))
                continue;

            var category = _categoryRepository.GetById(categoryId)
                ?? throw new InvalidOperationException(
                    "Categoria da revisão não encontrada.");

            recipe.Categories.Add(category);
        }

        // 5. Atualizar os ingredientes existentes
        foreach (var current in recipe.RecipeIngredients.ToList())
        {
            var updated = revision.Ingredients.FirstOrDefault(
                item => item.IngredientId == current.IngredientId);

            if (updated == null)
            {
                // Remover a associação que já não existe
                _recipeIngredientRepository.Delete(current.Id);
            }
            else
            {
                // Manter o ingrediente e atualizar quantidade/unidade
                current.Quantity = updated.Quantity;
                current.Unit = updated.Unit;
            }
        }

        // Adicionar ingredientes que ainda não estavam na receita
        foreach (var item in revision.Ingredients)
        {
            bool alreadyExists = recipe.RecipeIngredients.Any(
                current => current.IngredientId == item.IngredientId);

            if (!alreadyExists)
            {
                recipe.RecipeIngredients.Add(new RecipeIngredient
                {
                    IngredientId = item.IngredientId,
                    Quantity = item.Quantity,
                    Unit = item.Unit
                });
            }
        }

        // 6. Atualizar os passos de preparação
        foreach (var current in recipe.Steps.ToList())
        {
            var updated = revision.Steps.FirstOrDefault(
                step => step.Order == current.Order);

            if (updated == null)
            {
                // Remover o passo que deixou de existir
                _stepRepository.Delete(current.Id);
            }
            else
            {
                // Atualizar o conteúdo do passo existente
                current.Title = updated.Title;
                current.Description = updated.Description;
            }
        }

        // Adicionar passos novos
        foreach (var step in revision.Steps)
        {
            bool alreadyExists = recipe.Steps.Any(
                current => current.Order == step.Order);

            if (!alreadyExists)
            {
                recipe.Steps.Add(new Step
                {
                    Order = step.Order,
                    Title = step.Title,
                    Description = step.Description
                });
            }
        }

        // 7. Marcar a revisão como aprovada
        var now = DateTime.UtcNow;

        // A receita corrigida passa a estar aprovada
        recipe.Status = Status.Approved;

        revision.Status = Status.Approved;
        revision.ReviewedAt = now;
        revision.RejectionReason = null;

        recipe.ReviewedAt = now;
        recipe.RejectionReason = null;

        // Validar os ingredientes da revisão aprovada
        foreach (var item in revision.Ingredients)
        {
            var ingredient = _ingredientRepository.GetById(
                item.IngredientId);

            if (ingredient != null)
            {
                ingredient.IsValidated = true;
            }
        }

        // 8. Guardar todas as alterações de uma só vez
        _unitOfWork.SaveChanges();

        return true;
    }

    // Rejeitar uma revisão sem alterar a receita original
    public bool Reject(int revisionId, string? reason)
    {
        // O motivo da rejeição é obrigatório
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException(
                "Indica o motivo da rejeição.");
        }

        var revision = _reviewRepository
            .GetByIdWithDetails(revisionId);

        if (revision == null || revision.Status != Status.Pending)
        {
            return false;
        }

        revision.Status = Status.Rejected;
        revision.ReviewedAt = DateTime.UtcNow;
        revision.RejectionReason = reason.Trim();

        _unitOfWork.SaveChanges();

        return true;
    }

}
