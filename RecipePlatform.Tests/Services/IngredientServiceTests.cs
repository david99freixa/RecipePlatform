using Moq;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using Xunit;

namespace RecipePlatform.Tests.Services;

public class IngredientServiceTests
{
    private readonly Mock<IRepository<Ingredient>> _ingredients = new();
    private readonly Mock<IRepository<RecipeIngredient>> _links = new();
    private readonly Mock<IRepository<RecipeRevisionIngredient>> _revisionLinks = new();
    private readonly Mock<IUnitOfWork> _unit = new();
    private readonly IngredientService _service;
    private readonly Ingredient _source = new() { Id = 1, Title = "Ovo" };
    private readonly Ingredient _target = new() { Id = 2, Title = "Ovos", IsValidated = true };

    public IngredientServiceTests()
    {
        _service = new(_ingredients.Object, _links.Object, _revisionLinks.Object, _unit.Object);
        _ingredients.Setup(r => r.GetAll()).Returns(new List<Ingredient> { _source, _target });
        _ingredients.Setup(r => r.GetById(1)).Returns(_source);
        _ingredients.Setup(r => r.GetById(2)).Returns(_target);
        _links.Setup(r => r.GetAll()).Returns(new List<RecipeIngredient>());
        _revisionLinks.Setup(r => r.GetAll()).Returns(new List<RecipeRevisionIngredient>());
    }

    [Fact]
    public void Create_DuplicateName_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => _service.Create(new CreateIngredientDto { Title = " OVOS " }));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Create_ValidName_IsValidated()
    {
        var result = _service.Create(new CreateIngredientDto { Title = "  Farinha  " });
        Assert.Equal("Farinha", result.Title);
        Assert.True(result.IsValidated);
        _ingredients.Verify(r => r.Create(It.Is<Ingredient>(i => i.Title == "Farinha" && i.IsValidated)), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Fact]
    public void GetValidated_ExcludesPending()
    {
        Assert.Equal(2, Assert.Single(_service.GetValidated()).Id);
    }

    [Fact]
    public void Rename_Validated_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => _service.Rename(2, new CreateIngredientDto { Title = "Outro" }));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Rename_Pending_UpdatesName()
    {
        Assert.True(_service.Rename(1, new CreateIngredientDto { Title = "Ovo corrigido" }));
        Assert.Equal("Ovo corrigido", _source.Title);
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Fact]
    public void Delete_Associated_Throws()
    {
        _revisionLinks.Setup(r => r.GetAll()).Returns(new List<RecipeRevisionIngredient> { new() { IngredientId = 1 } });
        Assert.Throws<InvalidOperationException>(() => _service.Delete(1));
        _ingredients.Verify(r => r.Delete(It.IsAny<int>()), Times.Never());
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Delete_Validated_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => _service.Delete(2));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Delete_UnusedPending_Saves()
    {
        Assert.True(_service.Delete(1));
        _ingredients.Verify(r => r.Delete(1), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Fact]
    public void Merge_SameId_Throws()
    {
        Assert.Throws<ArgumentException>(() => _service.Merge(1, 1));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Merge_PendingTarget_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => _service.Merge(2, 1));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    // Uma fusão não pode duplicar ingredientes na mesma receita ou revisão.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Merge_DuplicateAssociation_DoesNotChangeLinks(bool revision)
    {
        var link = new RecipeIngredient { RecipeId = 5, IngredientId = 1 };
        var revLink = new RecipeRevisionIngredient { RecipeRevisionId = 6, IngredientId = 1 };
        _links.Setup(r => r.GetAll()).Returns(revision ? new List<RecipeIngredient> { link } : new List<RecipeIngredient> { link, new() { RecipeId = 5, IngredientId = 2 } });
        _revisionLinks.Setup(r => r.GetAll()).Returns(revision ? new List<RecipeRevisionIngredient> { revLink, new() { RecipeRevisionId = 6, IngredientId = 2 } } : new List<RecipeRevisionIngredient> { revLink });
        Assert.Throws<InvalidOperationException>(() => _service.Merge(1, 2));
        Assert.Equal(1, link.IngredientId);
        Assert.Equal(1, revLink.IngredientId);
        _ingredients.Verify(r => r.Delete(It.IsAny<int>()), Times.Never());
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Merge_ValidTarget_PreservesQuantitiesAndUnits()
    {
        var link = new RecipeIngredient { RecipeId = 5, IngredientId = 1, Ingredient = _source, Quantity = 2, Unit = IngredientUnit.Units };
        var revLink = new RecipeRevisionIngredient { RecipeRevisionId = 6, IngredientId = 1, Ingredient = _source, Quantity = 3, Unit = IngredientUnit.Grams };
        _links.Setup(r => r.GetAll()).Returns(new List<RecipeIngredient> { link });
        _revisionLinks.Setup(r => r.GetAll()).Returns(new List<RecipeRevisionIngredient> { revLink });
        Assert.True(_service.Merge(1, 2));
        Assert.Equal(2, link.IngredientId);
        Assert.Equal(2, revLink.IngredientId);
        Assert.Same(_target, link.Ingredient);
        Assert.Same(_target, revLink.Ingredient);
        Assert.Equal(2d, link.Quantity);
        Assert.Equal(3d, revLink.Quantity);
        Assert.Equal(IngredientUnit.Units, link.Unit);
        Assert.Equal(IngredientUnit.Grams, revLink.Unit);
        _ingredients.Verify(r => r.Delete(1), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }
}
