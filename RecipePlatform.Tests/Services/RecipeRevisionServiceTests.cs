using Moq;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using Xunit;

namespace RecipePlatform.Tests.Services;

public class RecipeRevisionServiceTests
{
    private readonly Mock<IRecipeRepository> _recipes = new();
    private readonly Mock<IRepository<RecipeRevision>> _revisions = new();
    private readonly Mock<IRepository<Category>> _categories = new();
    private readonly Mock<IRepository<Ingredient>> _ingredients = new();
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IUnitOfWork> _unit = new();
    private readonly Mock<IRecipeRevisionRepository> _reviews = new();
    private readonly Mock<IRepository<RecipeIngredient>> _links = new();
    private readonly Mock<IRepository<Step>> _steps = new();
    private readonly RecipeRevisionService _service;
    private readonly Recipe _recipe = new() { Id = 1, AuthorId = 2, Status = Status.Approved, Title = "Original" };

    public RecipeRevisionServiceTests()
    {
        _service = new(_recipes.Object, _revisions.Object, _categories.Object, _ingredients.Object, _users.Object, _unit.Object, _reviews.Object, _links.Object, _steps.Object);
        _users.Setup(r => r.CanSubmitRecipe(2)).Returns(true);
        _recipes.Setup(r => r.GetById(1)).Returns(_recipe);
        _recipes.Setup(r => r.GetForRevisionApproval(1)).Returns(_recipe);
        _revisions.Setup(r => r.GetAll()).Returns(new List<RecipeRevision>());
        _categories.Setup(r => r.GetById(1)).Returns(new Category { Id = 1 });
        _ingredients.Setup(r => r.GetAll()).Returns(new List<Ingredient>());
    }

    [Fact]
    public void Submit_OtherAuthor_Throws()
    {
        _recipe.AuthorId = 3;
        Assert.Throws<UnauthorizedAccessException>(() => _service.Submit(1, 2, RecipeTestData.ValidDto()));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Submit_ExistingPendingRevision_Throws()
    {
        _revisions.Setup(r => r.GetAll()).Returns(new List<RecipeRevision> { new() { RecipeId = 1, Status = Status.Pending } });
        Assert.Throws<InvalidOperationException>(() => _service.Submit(1, 2, RecipeTestData.ValidDto()));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Submit_NullIngredientOrStep_Throws(bool ingredient)
    {
        var dto = RecipeTestData.ValidDto();
        if (ingredient) dto.Ingredients[0] = null!;
        else dto.Steps[0] = null!;
        Assert.Throws<ArgumentException>(() => _service.Submit(1, 2, dto));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    // Submeter uma edição não altera a versão publicada.
    [Theory]
    [InlineData(Status.Approved)]
    [InlineData(Status.Rejected)]
    public void Submit_OwnRecipe_CreatesPendingRevision(Status status)
    {
        _recipe.Status = status;
        _revisions.Setup(r => r.Create(It.IsAny<RecipeRevision>())).Callback<RecipeRevision>(r => r.Id = 9);
        Assert.Equal(9, _service.Submit(1, 2, RecipeTestData.ValidDto()));
        Assert.Equal("Original", _recipe.Title);
        Assert.Equal(status, _recipe.Status);
        _revisions.Verify(r => r.Create(It.Is<RecipeRevision>(rev => rev.RecipeId == 1 && rev.Status == Status.Pending)), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Reject_EmptyReason_Throws(string? reason)
    {
        Assert.Throws<ArgumentException>(() => _service.Reject(9, reason));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Reject_PendingRevision_PreservesOriginal()
    {
        var revision = new RecipeRevision { Id = 9, RecipeId = 1, Status = Status.Pending, Title = "Alterada" };
        _reviews.Setup(r => r.GetByIdWithDetails(9)).Returns(revision);
        Assert.True(_service.Reject(9, " Corrigir título "));
        Assert.Equal(Status.Rejected, revision.Status);
        Assert.Equal("Corrigir título", revision.RejectionReason);
        Assert.NotNull(revision.ReviewedAt);
        Assert.Equal("Original", _recipe.Title);
        Assert.Equal(Status.Approved, _recipe.Status);
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Fact]
    public void Approve_PendingRevision_UpdatesOriginal()
    {
        var ingredient = new Ingredient { Id = 2, Title = "Ovos" };
        var revision = new RecipeRevision
        {
            Id = 9, RecipeId = 1, Status = Status.Pending, Title = "Alterada", Description = "Nova descrição", DurationInMinutes = 20, ImageUrl = "https://example.com/new.png",
            Categories = new() { new() { CategoryId = 1 } },
            Ingredients = new() { new() { IngredientId = 2, Quantity = 3, Unit = IngredientUnit.Units } },
            Steps = new() { new() { Order = 1, Title = "Preparar", Description = "Misturar" } }
        };
        _reviews.Setup(r => r.GetByIdWithDetails(9)).Returns(revision);
        _ingredients.Setup(r => r.GetById(2)).Returns(ingredient);
        Assert.True(_service.Approve(9));
        Assert.Equal("Alterada", _recipe.Title);
        Assert.Equal("https://example.com/new.png", _recipe.ImageUrl);
        Assert.Equal(Status.Approved, revision.Status);
        Assert.Equal(Status.Approved, _recipe.Status);
        Assert.Equal(1, Assert.Single(_recipe.Categories).Id);
        Assert.Equal(3d, Assert.Single(_recipe.RecipeIngredients).Quantity);
        Assert.Single(_recipe.Steps);
        Assert.True(ingredient.IsValidated);
        Assert.Equal(2, _recipe.AuthorId);
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }
    [Fact]
    public void Submit_NewImage_PreservesPublicImageUntilApproval()
    {
        _recipe.ImageUrl = "https://example.com/original.png";
        var dto = RecipeTestData.ValidDto();
        dto.ImageUrl = "https://example.com/new.png";
        _service.Submit(1, 2, dto);
        Assert.Equal("https://example.com/original.png", _recipe.ImageUrl);
        _revisions.Verify(r => r.Create(It.Is<RecipeRevision>(rev => rev.ImageUrl == dto.ImageUrl && rev.Status == Status.Pending)), Times.Once());
    }

    [Fact]
    public void Submit_InvalidImage_Throws()
    {
        var dto = RecipeTestData.ValidDto();
        dto.ImageUrl = "http://example.com/image.png";
        Assert.Throws<ArgumentException>(() => _service.Submit(1, 2, dto));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

}
