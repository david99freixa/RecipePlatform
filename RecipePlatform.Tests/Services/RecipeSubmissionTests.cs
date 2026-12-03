using Moq;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using Xunit;

namespace RecipePlatform.Tests.Services;

public class RecipeSubmissionTests
{
    private readonly Mock<IRecipeRepository> _recipes = new();
    private readonly Mock<IRepository<Category>> _categories = new();
    private readonly Mock<IRepository<Ingredient>> _ingredients = new();
    private readonly Mock<IUserService> _users = new();
    private readonly Mock<IUnitOfWork> _unit = new();
    private readonly RecipeService _service;

    public RecipeSubmissionTests()
    {
        _service = new(_recipes.Object, _categories.Object, _ingredients.Object, _unit.Object, _users.Object);
        _users.Setup(r => r.CanSubmitRecipe(2)).Returns(true);
        _categories.Setup(r => r.GetById(1)).Returns(new Category { Id = 1 });
        _ingredients.Setup(r => r.GetAll()).Returns(new List<Ingredient>());
    }

    [Theory]
    [InlineData("title")]
    [InlineData("duration")]
    [InlineData("ingredient")]
    [InlineData("step")]
    [InlineData("quantity")]
    [InlineData("duplicate")]
    [InlineData("order")]
    [InlineData("category")]
    public void SubmitRecipe_InvalidData_Throws(string field)
    {
        var dto = RecipeTestData.ValidDto();
        switch (field)
        {
            case "title": dto.Title = " "; break;
            case "duration": dto.DurationInMinutes = 0; break;
            case "ingredient": dto.Ingredients[0] = null!; break;
            case "step": dto.Steps[0] = null!; break;
            case "quantity": dto.Ingredients[0].Quantity = -1; break;
            case "duplicate": dto.Ingredients.Add(new() { Name = " OVOS ", Quantity = 1 }); break;
            case "order": dto.Steps[0].Order = 2; break;
            case "category": dto.CategoryIds[0] = 999; break;
        }
        Assert.Throws<ArgumentException>(() => _service.SubmitRecipe(dto, 2));
        _recipes.Verify(r => r.Create(It.IsAny<Recipe>()), Times.Never());
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void SubmitRecipe_BlockedUser_Throws()
    {
        _users.Setup(r => r.CanSubmitRecipe(2)).Returns(false);
        Assert.Throws<InvalidOperationException>(() => _service.SubmitRecipe(RecipeTestData.ValidDto(), 2));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void SubmitRecipe_ValidData_CreatesPendingRecipe()
    {
        _recipes.Setup(r => r.Create(It.IsAny<Recipe>())).Callback<Recipe>(r => r.Id = 10);
        Assert.Equal(10, _service.SubmitRecipe(RecipeTestData.ValidDto(), 2));
        _recipes.Verify(r => r.Create(It.Is<Recipe>(recipe => recipe.AuthorId == 2 && recipe.Status == Status.Pending && recipe.RecipeIngredients.Count == 1)), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Fact]
    public void UpdateForAdmin_PendingRevision_Throws()
    {
        var recipe = new Recipe { Id = 1, AuthorId = 2, Status = Status.Approved, Title = "Original" };
        _recipes.Setup(r => r.GetForRevisionApproval(1)).Returns(recipe);
        _recipes.Setup(r => r.HasPendingRevision(1)).Returns(true);
        Assert.Throws<InvalidOperationException>(() => _service.UpdateForAdmin(1, RecipeTestData.ValidDto()));
        Assert.Equal("Original", recipe.Title);
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void UpdateForAdmin_ApprovedRecipe_PreservesAuthorAndStatus()
    {
        var recipe = new Recipe { Id = 1, AuthorId = 2, Status = Status.Approved, Title = "Original", Comments = new() { new() { Text = "Teste" } } };
        _recipes.Setup(r => r.GetForRevisionApproval(1)).Returns(recipe);
        Assert.True(_service.UpdateForAdmin(1, RecipeTestData.ValidDto()));
        Assert.Equal("Receita de teste", recipe.Title);
        Assert.Equal(2, recipe.AuthorId);
        Assert.Equal(Status.Approved, recipe.Status);
        Assert.Single(recipe.Comments);
        Assert.True(Assert.Single(recipe.RecipeIngredients).Ingredient.IsValidated);
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }
    [Theory]
    [InlineData("http://example.com/image.png")]
    [InlineData("javascript:alert(1)")]
    [InlineData("//example.com/image.png")]
    public void SubmitRecipe_InvalidImage_Throws(string imageUrl)
    {
        var dto = RecipeTestData.ValidDto();
        dto.ImageUrl = imageUrl;
        Assert.Throws<ArgumentException>(() => _service.SubmitRecipe(dto, 2));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Theory]
    [InlineData("https://example.com/image.png", "https://example.com/image.png")]
    [InlineData("/images/recipes/arroz-de-frango.webp", "/images/recipes/arroz-de-frango.webp")]
    [InlineData("   ", null)]
    public void SubmitRecipe_ValidOptionalImage_SavesImage(string imageUrl, string? expected)
    {
        var dto = RecipeTestData.ValidDto();
        dto.ImageUrl = imageUrl;
        _service.SubmitRecipe(dto, 2);
        _recipes.Verify(r => r.Create(It.Is<Recipe>(recipe => recipe.ImageUrl == expected)), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

}
