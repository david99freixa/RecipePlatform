using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;

namespace RecipePlatform.Services;

public class IngredientService : IIngredientService
{
    private readonly IRepository<Ingredient> _ingredientRepository;
    private readonly IRepository<RecipeIngredient> _recipeIngredientRepository;
    private readonly IRepository<RecipeRevisionIngredient> _revisionIngredientRepository;
    private readonly IUnitOfWork _unitOfWork;

    public IngredientService(
        IRepository<Ingredient> ingredientRepository,
        IRepository<RecipeIngredient> recipeIngredientRepository,
        IRepository<RecipeRevisionIngredient> revisionIngredientRepository,
        IUnitOfWork unitOfWork)
    {
        _ingredientRepository = ingredientRepository;
        _recipeIngredientRepository = recipeIngredientRepository;
        _revisionIngredientRepository = revisionIngredientRepository;
        _unitOfWork = unitOfWork;
    }
    // Listar todos os ingredientes
    public List<IngredientDto> GetAll()
    {
        return _ingredientRepository.GetAll()
            .OrderBy(item => item.IsValidated)
            .ThenBy(item => item.Title)
            .Select(item => new IngredientDto
            {
                Id = item.Id,
                Title = item.Title,
                IsValidated = item.IsValidated
            })
            .ToList();
    }

    // Criar um ingrediente através do administrador
    public IngredientDto Create(CreateIngredientDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var title = dto.Title?.Trim() ?? "";

        // Validar o nome do ingrediente
        if (string.IsNullOrWhiteSpace(title) ||
            title.Length > 150)
        {
            throw new ArgumentException(
                "O nome do ingrediente é inválido.");
        }

        // Impedir ingredientes com o mesmo nome
        var exists = _ingredientRepository.GetAll()
            .Any(item => string.Equals(
                item.Title.Trim(),
                title,
                StringComparison.OrdinalIgnoreCase));

        if (exists)
        {
            throw new InvalidOperationException(
                "Este ingrediente já existe.");
        }

        // Ingredientes criados pelo administrador
        // ficam imediatamente validados
        var ingredient = new Ingredient
        {
            Title = title,
            IsValidated = true
        };

        _ingredientRepository.Create(ingredient);
        _unitOfWork.SaveChanges();

        return new IngredientDto
        {
            Id = ingredient.Id,
            Title = ingredient.Title,
            IsValidated = ingredient.IsValidated
        };
    }

    // Validar um ingrediente existente
    public bool Validate(int id)
    {
        var ingredient = _ingredientRepository.GetById(id);

        if (ingredient == null)
        {
            return false;
        }

        ingredient.IsValidated = true;

        _ingredientRepository.Update(ingredient);
        _unitOfWork.SaveChanges();

        return true;
    }

    // Corrigir o nome de um ingrediente por validar
    public bool Rename(int id, CreateIngredientDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var ingredient = _ingredientRepository.GetById(id);

        if (ingredient == null)
        {
            return false;
        }

        // Proteger os ingredientes anteriormente validados
        if (ingredient.IsValidated)
        {
            throw new InvalidOperationException(
                "Não é possível alterar um ingrediente já validado.");
        }

        var title = dto.Title?.Trim() ?? "";

        // Validar o novo nome
        if (string.IsNullOrWhiteSpace(title) ||
            title.Length > 150)
        {
            throw new ArgumentException(
                "O nome do ingrediente é inválido.");
        }

        // Impedir nomes duplicados
        var exists = _ingredientRepository.GetAll()
            .Any(item => item.Id != id &&
                string.Equals(
                    item.Title.Trim(),
                    title,
                    StringComparison.OrdinalIgnoreCase));

        if (exists)
        {
            throw new InvalidOperationException(
                "Este ingrediente já existe.");
        }

        ingredient.Title = title;

        _ingredientRepository.Update(ingredient);
        _unitOfWork.SaveChanges();

        return true;
    }

    // Consultar ingredientes validados para as sugestões
    public List<IngredientDto> GetValidated()
    {
        return _ingredientRepository.GetAll()
            .Where(item => item.IsValidated)
            .OrderBy(item => item.Title)
            .Select(item => new IngredientDto
            {
                Id = item.Id,
                Title = item.Title,
                IsValidated = item.IsValidated
            })
            .ToList();
    }

    // Eliminar um ingrediente por validar e sem associações
    public bool Delete(int id)
    {
        var ingredient = _ingredientRepository.GetById(id);

        if (ingredient == null)
        {
            return false;
        }

        // Proteger os ingredientes já validados
        if (ingredient.IsValidated)
        {
            throw new InvalidOperationException(
                "Não é possível eliminar um ingrediente validado.");
        }

        // Verificar se está associado a receitas
        var hasRecipes = _recipeIngredientRepository.GetAll()
            .Any(item => item.IngredientId == id);

        // Verificar se está associado a revisões
        var hasRevisions = _revisionIngredientRepository.GetAll()
            .Any(item => item.IngredientId == id);

        if (hasRecipes || hasRevisions)
        {
            throw new InvalidOperationException(
                "Este ingrediente está associado a receitas ou revisões. " +
                "Utiliza a opção de fundir ingredientes.");
        }

        _ingredientRepository.Delete(id);

        _unitOfWork.SaveChanges();

        return true;
    }

    // Fundir um ingrediente com outro já existente
    public bool Merge(int sourceId, int targetId)
    {
        // Impedir a fusão de um ingrediente consigo próprio
        if (sourceId == targetId)
        {
            throw new ArgumentException(
                "Seleciona dois ingredientes diferentes.");
        }

        var source = _ingredientRepository.GetById(sourceId);
        var target = _ingredientRepository.GetById(targetId);

        if (source == null || target == null)
        {
            return false;
        }

        // O ingrediente que vamos manter deve estar validado
        if (!target.IsValidated)
        {
            throw new InvalidOperationException(
                "O ingrediente de destino deve estar validado.");
        }

        // Consultar as associações existentes
        var recipeIngredients = _recipeIngredientRepository.GetAll();

        var revisionIngredients = _revisionIngredientRepository.GetAll();

        // Obter as associações do ingrediente a eliminar
        var sourceRecipes = recipeIngredients
            .Where(item => item.IngredientId == sourceId)
            .ToList();

        var sourceRevisions = revisionIngredients
            .Where(item => item.IngredientId == sourceId)
            .ToList();

        // Verificar duplicados nas receitas
        foreach (var item in sourceRecipes)
        {
            var exists = recipeIngredients.Any(other =>
                other.RecipeId == item.RecipeId &&
                other.IngredientId == targetId);

            if (exists)
            {
                throw new InvalidOperationException(
                    "Uma receita já contém ambos os ingredientes.");
            }
        }

        // Verificar duplicados nas revisões
        foreach (var item in sourceRevisions)
        {
            var exists = revisionIngredients.Any(other =>
                other.RecipeRevisionId == item.RecipeRevisionId &&
                other.IngredientId == targetId);

            if (exists)
            {
                throw new InvalidOperationException(
                    "Uma revisão já contém ambos os ingredientes.");
            }
        }

        // Transferir as associações das receitas
        foreach (var item in sourceRecipes)
        {
            item.IngredientId = targetId;
            item.Ingredient = target;
        }

        // Transferir as associações das revisões
        foreach (var item in sourceRevisions)
        {
            item.IngredientId = targetId;
            item.Ingredient = target;
        }

        // Eliminar o ingrediente duplicado
        _ingredientRepository.Delete(sourceId);

        // Guardar todas as alterações de uma só vez
        _unitOfWork.SaveChanges();

        return true;
    }
}