using Moq;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using Xunit;
using Microsoft.AspNetCore.Identity;

namespace RecipePlatform.Tests.Services;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IUnitOfWork> _unit = new();
    private readonly PasswordHasher<User> _hasher = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _service = new(_users.Object, _unit.Object, _hasher);
    }

    [Fact]
    public void Register_ValidData_CreatesNormalUserWithHash()
    {
        var user = _service.Register(new RegisterDto { Name = "  Teste  ", Email = " TEST@example.test ", Password = "TestPass123!" });
        Assert.Equal(Role.User, user.Role);
        Assert.False(user.IsBlocked);
        Assert.Equal("test@example.test", user.Email);
        Assert.Equal("Teste", user.Name);
        Assert.NotEqual("TestPass123!", user.PasswordHash);
        Assert.NotEqual(PasswordVerificationResult.Failed, _hasher.VerifyHashedPassword(user, user.PasswordHash, "TestPass123!"));
        _users.Verify(r => r.Create(user), Times.Once());
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Fact]
    public void Register_DuplicateEmail_Throws()
    {
        _users.Setup(r => r.GetUserByEmail("test@example.test")).Returns(new User());
        Assert.Throws<InvalidOperationException>(() => _service.Register(new RegisterDto { Name = "Teste", Email = " TEST@example.test ", Password = "TestPass123!" }));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    public void Register_InvalidPassword_Throws(string password)
    {
        Assert.Throws<ArgumentException>(() => _service.Register(new RegisterDto { Name = "Teste", Email = "test@example.test", Password = password }));
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Theory]
    [InlineData(false, "TestPass123!", true)]
    [InlineData(false, "wrong", false)]
    [InlineData(true, "TestPass123!", false)]
    public void Login_ValidatesPasswordAndBlock(bool blocked, string password, bool expected)
    {
        var user = new User { Id = 2, Email = "test@example.test", IsBlocked = blocked };
        user.PasswordHash = _hasher.HashPassword(user, "TestPass123!");
        _users.Setup(r => r.GetUserByEmail(user.Email)).Returns(user);
        var result = _service.Login(new LoginDto { Email = " TEST@example.test ", Password = password });
        if (expected) Assert.Same(user, result);
        else Assert.Null(result);
    }
}
