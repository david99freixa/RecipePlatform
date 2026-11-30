using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services.Interfaces;

namespace RecipePlatform.Services;

public class RatingService : IRatingService
{
    private readonly IRepository<Rating> _ratingRepository;
    private readonly IRecipeRepository _recipeRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RatingService(
        IRepository<Rating> ratingRepository,
        IRecipeRepository recipeRepository,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork)
    {
        _ratingRepository = ratingRepository;
        _recipeRepository = recipeRepository;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public int Create(int recipeId, int userId, int value)
    {
        // 1. Validar se a avaliação está entre 1 e 5
        if (value < 1 || value > 5)
        {
            throw new ArgumentException(
                "A avaliação deve ser entre 1 e 5.");
        }

        // 2. Confirmar que o utilizador não está bloqueado
        var user = _userRepository.GetById(userId);

        if (user == null || user.IsBlocked)
        {
            throw new UnauthorizedAccessException(
                "O utilizador não pode avaliar receitas.");
        }

        // 3. Só permitir avaliar receitas aprovadas
        var recipe = _recipeRepository.GetById(recipeId);

        if (recipe == null || recipe.Status != Status.Approved)
        {
            throw new KeyNotFoundException(
                "Receita aprovada não encontrada.");
        }

        // Impedir que o autor avalie a própria receita
        if (recipe.AuthorId == userId)
        {
            throw new InvalidOperationException(
                "Não podes avaliar a tua própria receita.");
        }

        // 4. Impedir uma segunda avaliação na mesma receita
        bool alreadyRated = _ratingRepository.GetAll()
            .Any(rating =>
                rating.UserId == userId &&
                rating.RecipeId == recipeId);

        if (alreadyRated)
        {
            throw new InvalidOperationException(
                "Já avaliaste esta receita.");
        }

        // 5. Criar a entidade Rating
        var rating = new Rating
        {
            UserId = userId,
            RecipeId = recipeId,
            Value = value
        };

        // 6. Guardar na base de dados
        _ratingRepository.Create(rating);
        _unitOfWork.SaveChanges();

        return rating.Id;
    }
}
