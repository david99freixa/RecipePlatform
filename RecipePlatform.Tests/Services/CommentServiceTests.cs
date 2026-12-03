using Moq;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using Xunit;

namespace RecipePlatform.Tests.Services;

public class CommentServiceTests
{
    private readonly Mock<IRepository<Comment>> _comments = new();
    private readonly Mock<IRecipeRepository> _recipes = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IUnitOfWork> _unit = new();
    private readonly CommentService _service;

    public CommentServiceTests()
    {
        _service = new(_comments.Object, _recipes.Object, _users.Object, _unit.Object);
        _users.Setup(r => r.GetById(2)).Returns(new User { Id = 2 });
        _recipes.Setup(r => r.GetById(1)).Returns(new Recipe { Id = 1, Status = Status.Approved });
    }

    // Um comentário válido é guardado sem espaços desnecessários.
    [Fact]
    public void Create_ValidText_SavesComment()
    {
        _comments.Setup(r => r.Create(It.IsAny<Comment>())).Callback<Comment>(c => c.Id = 10);
        Assert.Equal(10, _service.Create(1, 2, "  Muito bom!  "));
        _comments.Verify(r => r.Create(It.Is<Comment>(c => c.Text == "Muito bom!" && c.UserId == 2 && c.RecipeId == 1)), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyText_Throws(string text)
    {
        Assert.Throws<ArgumentException>(() => _service.Create(1, 2, text));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Create_LongText_Throws()
    {
        Assert.Throws<ArgumentException>(() => _service.Create(1, 2, new string('a', 1001)));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Create_UnapprovedRecipe_Throws()
    {
        _recipes.Setup(r => r.GetById(1)).Returns(new Recipe { Status = Status.Pending });
        Assert.Throws<KeyNotFoundException>(() => _service.Create(1, 2, "Teste"));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Create_BlockedUser_Throws()
    {
        _users.Setup(r => r.GetById(2)).Returns(new User { IsBlocked = true });
        Assert.Throws<UnauthorizedAccessException>(() => _service.Create(1, 2, "Teste"));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    // Apenas o autor pode modificar o comentário.
    [Fact]
    public void Update_OwnComment_ChangesText()
    {
        var comment = new Comment { Id = 3, RecipeId = 1, UserId = 2, Text = "Antes" };
        _comments.Setup(r => r.GetById(3)).Returns(comment);
        Assert.True(_service.Update(1, 3, 2, "Depois"));
        Assert.Equal("Depois", comment.Text);
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Fact]
    public void Update_OtherAuthor_Throws()
    {
        var comment = new Comment { Id = 3, RecipeId = 1, UserId = 4, Text = "Antes" };
        _comments.Setup(r => r.GetById(3)).Returns(comment);
        Assert.Throws<UnauthorizedAccessException>(() => _service.Update(1, 3, 2, "Depois"));
        Assert.Equal("Antes", comment.Text);
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Delete_OtherAuthor_Throws()
    {
        _comments.Setup(r => r.GetById(3)).Returns(new Comment { RecipeId = 1, UserId = 4 });
        Assert.Throws<UnauthorizedAccessException>(() => _service.Delete(1, 3, 2));
        _comments.Verify(r => r.Delete(It.IsAny<int>()), Times.Never());
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void Delete_OwnComment_Saves()
    {
        _comments.Setup(r => r.GetById(3)).Returns(new Comment { Id = 3, RecipeId = 1, UserId = 2 });
        Assert.True(_service.Delete(1, 3, 2));
        _comments.Verify(r => r.Delete(3), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }
}
