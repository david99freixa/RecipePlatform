using Moq;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services;
using Xunit;

namespace RecipePlatform.Tests.Services;

public class RatingServiceTests
{
    // Simular as dependências do RatingService
    private readonly Mock<IRepository<Rating>> _ratingRepository = new();
    private readonly Mock<IRecipeRepository> _recipeRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private readonly RatingService _service;

    public RatingServiceTests()
    {
        // Criar o Service real com dependências simuladas
        _service = new RatingService(
            _ratingRepository.Object,
            _recipeRepository.Object,
            _userRepository.Object,
            _unitOfWork.Object);

        // Simular um utilizador ativo
        _userRepository
            .Setup(repo => repo.GetById(2))
            .Returns(new User
            {
                Id = 2,
                IsBlocked = false
            });

        // Simular uma receita aprovada de outro autor
        _recipeRepository
            .Setup(repo => repo.GetById(1))
            .Returns(new Recipe
            {
                Id = 1,
                AuthorId = 3,
                Status = Status.Approved
            });

        // Simular uma lista sem avaliações
        _ratingRepository
            .Setup(repo => repo.GetAll())
            .Returns(new List<Rating>());
    }

    // Impedir avaliações fora do intervalo permitido
    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Create_InvalidRating_ThrowsException(int value)
    {
        Assert.Throws<ArgumentException>(() =>
            _service.Create(1, 2, value));

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Never());
    }

    // Impedir avaliações de utilizadores bloqueados
    [Fact]
    public void Create_BlockedUser_ThrowsException()
    {
        _userRepository
            .Setup(repo => repo.GetById(2))
            .Returns(new User
            {
                Id = 2,
                IsBlocked = true
            });

        Assert.Throws<UnauthorizedAccessException>(() =>
            _service.Create(1, 2, 5));

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Never());
    }

    // Impedir avaliações de receitas não aprovadas
    [Theory]
    [InlineData(Status.Draft)]
    [InlineData(Status.Pending)]
    [InlineData(Status.Rejected)]
    public void Create_UnapprovedRecipe_ThrowsException(Status status)
    {
        _recipeRepository
            .Setup(repo => repo.GetById(1))
            .Returns(new Recipe
            {
                Id = 1,
                AuthorId = 3,
                Status = status
            });

        Assert.Throws<KeyNotFoundException>(() =>
            _service.Create(1, 2, 5));

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Never());
    }

    // Impedir o autor de avaliar a própria receita
    [Fact]
    public void Create_OwnRecipe_ThrowsException()
    {
        _recipeRepository
            .Setup(repo => repo.GetById(1))
            .Returns(new Recipe
            {
                Id = 1,
                AuthorId = 2,
                Status = Status.Approved
            });

        Assert.Throws<InvalidOperationException>(() =>
            _service.Create(1, 2, 5));

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Never());
    }

    // Impedir avaliações duplicadas
    [Fact]
    public void Create_DuplicateRating_ThrowsException()
    {
        _ratingRepository
            .Setup(repo => repo.GetAll())
            .Returns(new List<Rating>
            {
                new Rating
                {
                    RecipeId = 1,
                    UserId = 2,
                    Value = 4
                }
            });

        Assert.Throws<InvalidOperationException>(() =>
            _service.Create(1, 2, 5));

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Never());
    }

    // Permitir avaliações válidas
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Create_ValidRating_SavesRating(int value)
    {
        // Simular o ID atribuído ao guardar a avaliação
        _ratingRepository
            .Setup(repo => repo.Create(It.IsAny<Rating>()))
            .Callback<Rating>(rating => rating.Id = 10);

        var result = _service.Create(1, 2, value);

        Assert.Equal(10, result);

        // Confirmar os dados da avaliação criada
        _ratingRepository.Verify(repo =>
            repo.Create(It.Is<Rating>(rating =>
                rating.RecipeId == 1 &&
                rating.UserId == 2 &&
                rating.Value == value)),
            Times.Once());

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Once());
    }
}