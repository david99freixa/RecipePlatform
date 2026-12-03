using Moq;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using Xunit;

namespace RecipePlatform.Tests.Services;

public class FavoriteServiceTests
{
    private readonly Mock<IRepository<Favorite>> _favorites = new();
    private readonly Mock<IRecipeRepository> _recipes = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IUnitOfWork> _unit = new();
    private readonly FavoriteService _service;

    public FavoriteServiceTests()
    {
        _service = new(_favorites.Object, _recipes.Object, _users.Object, _unit.Object);
        _users.Setup(r => r.GetById(2)).Returns(new User { Id = 2 });
        _recipes.Setup(r => r.GetById(1)).Returns(new Recipe { Id = 1, Status = Status.Approved });
        _favorites.Setup(r => r.GetAll()).Returns(new List<Favorite>());
    }

    [Fact]
    public void Add_ValidFavorite_Saves()
    {
        _favorites.Setup(r => r.Create(It.IsAny<Favorite>())).Callback<Favorite>(f => f.Id = 10);
        Assert.Equal(10, _service.Add(1, 2));
        _favorites.Verify(r => r.Create(It.Is<Favorite>(f => f.UserId == 2 && f.RecipeId == 1)), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Fact]
    public void Add_Duplicate_Throws()
    {
        _favorites.Setup(r => r.GetAll()).Returns(new List<Favorite> { new() { UserId = 2, RecipeId = 1 } });
        Assert.Throws<InvalidOperationException>(() => _service.Add(1, 2));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Add_UnapprovedRecipe_Throws()
    {
        _recipes.Setup(r => r.GetById(1)).Returns(new Recipe { Status = Status.Pending });
        Assert.Throws<KeyNotFoundException>(() => _service.Add(1, 2));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Add_BlockedUser_Throws()
    {
        _users.Setup(r => r.GetById(2)).Returns(new User { IsBlocked = true });
        Assert.Throws<UnauthorizedAccessException>(() => _service.Add(1, 2));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    // Remover apenas o favorito do utilizador autenticado.
    [Fact]
    public void Remove_OtherUsersFavorite_ReturnsFalse()
    {
        _favorites.Setup(r => r.GetAll()).Returns(new List<Favorite> { new() { Id = 5, UserId = 3, RecipeId = 1 } });
        Assert.False(_service.Remove(1, 2));
        _favorites.Verify(r => r.Delete(It.IsAny<int>()), Times.Never());
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Remove_OwnFavorite_Saves()
    {
        _favorites.Setup(r => r.GetAll()).Returns(new List<Favorite> { new() { Id = 5, UserId = 2, RecipeId = 1 } });
        Assert.True(_service.Remove(1, 2));
        _favorites.Verify(r => r.Delete(5), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Fact]
    public void GetMine_ReturnsOnlyOwnFavorites()
    {
        _favorites.Setup(r => r.GetAll()).Returns(new List<Favorite> { new() { UserId = 2, RecipeId = 1 }, new() { UserId = 3, RecipeId = 2 } });
        _recipes.Setup(r => r.GetApproved()).Returns(new List<Recipe> { new() { Id = 1, Author = new User { Name = "Autor" } }, new() { Id = 2, Author = new User { Name = "Autor" } } });
        Assert.Equal(1, Assert.Single(_service.GetMine(2)).Id);
    }
}
