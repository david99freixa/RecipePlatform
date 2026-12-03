using Moq;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services;
using RecipePlatform.Services.Interfaces;
using Xunit;

namespace RecipePlatform.Tests.Services;

public class RecipeServiceTests
{
    private readonly Mock<IRecipeRepository> _recipeRepository = new();
    private readonly Mock<IRepository<Category>> _categoryRepository = new();
    private readonly Mock<IRepository<Ingredient>> _ingredientRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IUserService> _userService = new();

    private readonly RecipeService _service;

    public RecipeServiceTests()
    {
        // Criar o Service com dependências simuladas
        _service = new RecipeService(
            _recipeRepository.Object,
            _categoryRepository.Object,
            _ingredientRepository.Object,
            _unitOfWork.Object,
            _userService.Object);
    }

    // Permitir eliminar receitas próprias em diferentes estados
    [Theory]
    [InlineData(Status.Approved)]
    [InlineData(Status.Pending)]
    [InlineData(Status.Rejected)]
    public void DeleteForAuthor_OwnRecipe_ReturnsTrue(Status status)
    {
        var recipe = new Recipe
        {
            Id = 1,
            AuthorId = 2,
            Status = status
        };

        _recipeRepository
            .Setup(repo => repo.GetById(1))
            .Returns(recipe);

        _recipeRepository
            .Setup(repo => repo.Delete(1))
            .Returns(recipe);

        var result = _service.DeleteForAuthor(1, 2);

        Assert.True(result);

        _recipeRepository.Verify(
            repo => repo.Delete(1), Times.Once());

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Once());
    }

    // Impedir a eliminação de receitas de outros autores
    [Fact]
    public void DeleteForAuthor_OtherAuthor_ReturnsFalse()
    {
        _recipeRepository
            .Setup(repo => repo.GetById(1))
            .Returns(new Recipe
            {
                Id = 1,
                AuthorId = 3
            });

        var result = _service.DeleteForAuthor(1, 2);

        Assert.False(result);

        _recipeRepository.Verify(
            repo => repo.Delete(It.IsAny<int>()),
            Times.Never());

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Never());
    }

    // Impedir rejeições sem motivo
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectRecipe_InvalidReason_ThrowsException(string? reason)
    {
        Assert.Throws<ArgumentException>(() =>
            _service.RejectRecipe(1, reason));

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Never());
    }

    // Rejeitar uma receita pendente com um motivo válido
    [Fact]
    public void RejectRecipe_ValidReason_UpdatesStatus()
    {
        var recipe = new Recipe
        {
            Id = 1,
            Status = Status.Pending
        };

        _recipeRepository
            .Setup(repo => repo.GetById(1))
            .Returns(recipe);

        var result = _service.RejectRecipe(
            1, "Descrição incompleta.");

        Assert.True(result);
        Assert.Equal(Status.Rejected, recipe.Status);
        Assert.Equal("Descrição incompleta.", recipe.RejectionReason);
        Assert.NotNull(recipe.ReviewedAt);

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Once());
    }

    // Aprovar uma receita e validar os seus ingredientes
    [Fact]
    public void ApproveRecipe_PendingRecipe_ValidatesIngredients()
    {
        var ingredient = new Ingredient
        {
            Id = 1,
            Title = "Ovos",
            IsValidated = false
        };

        var recipe = new Recipe
        {
            Id = 1,
            Status = Status.Pending,
            RecipeIngredients = new List<RecipeIngredient>
            {
                new RecipeIngredient
                {
                    IngredientId = 1,
                    Ingredient = ingredient,
                    Quantity = 2
                }
            }
        };

        _recipeRepository
            .Setup(repo => repo.GetForRevisionApproval(1))
            .Returns(recipe);

        _ingredientRepository
            .Setup(repo => repo.GetById(1))
            .Returns(ingredient);

        var result = _service.ApproveRecipe(1);

        Assert.True(result);
        Assert.Equal(Status.Approved, recipe.Status);
        Assert.True(ingredient.IsValidated);
        Assert.NotNull(recipe.ReviewedAt);
        Assert.Null(recipe.RejectionReason);

        _unitOfWork.Verify(
            unit => unit.SaveChanges(), Times.Once());
    }
}