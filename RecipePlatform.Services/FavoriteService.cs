using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;

namespace RecipePlatform.Services;

public class FavoriteService : IFavoriteService
{
    private readonly IRepository<Favorite> _favoriteRepository;
    private readonly IRecipeRepository _recipeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public FavoriteService(
        IRepository<Favorite> favoriteRepository,
        IRecipeRepository recipeRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _favoriteRepository = favoriteRepository;
        _recipeRepository = recipeRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public int Add(int recipeId, int userId)
    {
        // Verificar se o utilizador pode adicionar favoritos
        ValidateUser(userId);

        // Só é possível guardar receitas aprovadas
        var recipe = _recipeRepository.GetById(recipeId);

        if (recipe == null || recipe.Status != Status.Approved)
        {
            throw new KeyNotFoundException(
                "Receita aprovada não encontrada.");
        }

        // Impedir favoritos repetidos
        bool alreadyFavorite = _favoriteRepository.GetAll()
            .Any(favorite =>
                favorite.UserId == userId &&
                favorite.RecipeId == recipeId);

        if (alreadyFavorite)
        {
            throw new InvalidOperationException(
                "Esta receita já está nos favoritos.");
        }

        // Criar a relação entre utilizador e receita
        var favorite = new Favorite
        {
            UserId = userId,
            RecipeId = recipeId
        };

        _favoriteRepository.Create(favorite);
        _unitOfWork.SaveChanges();

        return favorite.Id;
    }

    public bool Remove(int recipeId, int userId)
    {
        ValidateUser(userId);

        // Procurar o favorito pertencente ao utilizador
        var favorite = _favoriteRepository.GetAll()
            .FirstOrDefault(item =>
                item.UserId == userId &&
                item.RecipeId == recipeId);

        if (favorite == null)
            return false;

        // Remover a relação da base de dados
        _favoriteRepository.Delete(favorite.Id);
        _unitOfWork.SaveChanges();

        return true;
    }

    public List<RecipeSummaryDto> GetMine(int userId)
    {
        ValidateUser(userId);

        // Obter os IDs das receitas favoritas
        var recipeIds = _favoriteRepository.GetAll()
            .Where(favorite => favorite.UserId == userId)
            .Select(favorite => favorite.RecipeId)
            .ToHashSet();

        // Consultar apenas receitas públicas e aprovadas
        var recipes = _recipeRepository.GetApproved()
            .Where(recipe => recipeIds.Contains(recipe.Id));

        // Mapping: transformar Entities em DTOs para a API
        return recipes.Select(recipe => new RecipeSummaryDto
        {
            Id = recipe.Id,
            Title = recipe.Title,
            ImageUrl = recipe.ImageUrl,
            AuthorName = recipe.Author.Name,
            DurationInMinutes = recipe.DurationInMinutes,
            Difficulty = recipe.Difficulty.ToString()
        }).ToList();
    }

    private void ValidateUser(int userId)
    {
        // Confirmar que o utilizador existe e não está bloqueado
        var user = _userRepository.GetById(userId);

        if (user == null || user.IsBlocked)
        {
            throw new UnauthorizedAccessException(
                "O utilizador não tem permissão.");
        }
    }
}
