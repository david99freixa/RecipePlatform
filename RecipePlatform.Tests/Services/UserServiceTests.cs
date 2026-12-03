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

public class UserServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IUnitOfWork> _unit = new();
    private readonly PasswordHasher<User> _hasher = new();
    private readonly User _user = new() { Id = 2, Name = "Teste", Email = "user@example.test" };
    private readonly UserService _service;

    public UserServiceTests()
    {
        _service = new(_users.Object, _unit.Object, _hasher);
        _users.Setup(r => r.GetById(2)).Returns(_user);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void CanSubmitRecipe_DependsOnBlock(bool blocked, bool expected)
    {
        _user.IsBlocked = blocked;
        Assert.Equal(expected, _service.CanSubmitRecipe(2));
    }

    [Fact]
    public void SetBlocked_Admin_Throws()
    {
        _user.Role = Role.Admin;
        Assert.Throws<InvalidOperationException>(() => _service.SetBlocked(2, true));
        Assert.False(_user.IsBlocked);
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SetBlocked_NormalUser_Updates(bool blocked)
    {
        _user.IsBlocked = !blocked;
        Assert.True(_service.SetBlocked(2, blocked));
        Assert.Equal(blocked, _user.IsBlocked);
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    [Fact]
    public void GetProfile_BlockedUser_Throws()
    {
        _user.IsBlocked = true;
        Assert.Throws<UnauthorizedAccessException>(() => _service.GetProfile(2));
    }

    [Fact]
    public void UpdateProfile_DuplicateEmail_Throws()
    {
        _users.Setup(r => r.GetUserByEmail("other@example.test")).Returns(new User { Id = 3 });
        Assert.Throws<InvalidOperationException>(() => _service.UpdateProfile(2, new UpdateProfileDto { Name = "Nome", Email = " OTHER@example.test " }));
        Assert.Equal("user@example.test", _user.Email);
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void UpdateProfile_ValidData_NormalizesEmail()
    {
        _service.UpdateProfile(2, new UpdateProfileDto { Name = "  Nome novo  ", Email = " NEW@example.test " });
        Assert.Equal("Nome novo", _user.Name);
        Assert.Equal("new@example.test", _user.Email);
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }

    // Passwords de teste são fictícias; verificamos o hash real.
    [Fact]
    public void ChangePassword_WrongCurrentPassword_Throws()
    {
        var originalHash = _hasher.HashPassword(_user, "OldTestPass123!");
        _user.PasswordHash = originalHash;
        Assert.Throws<ArgumentException>(() => _service.ChangePassword(2, new ChangePasswordDto { CurrentPassword = "Errada", NewPassword = "NewTestPass123!" }));
        Assert.Equal(originalHash, _user.PasswordHash);
        _unit.Verify(u => u.SaveChanges(), Times.Never());
    }

    [Fact]
    public void ChangePassword_ValidPassword_StoresHash()
    {
        _user.PasswordHash = _hasher.HashPassword(_user, "OldTestPass123!");
        _service.ChangePassword(2, new ChangePasswordDto { CurrentPassword = "OldTestPass123!", NewPassword = "NewTestPass123!" });
        Assert.NotEqual("NewTestPass123!", _user.PasswordHash);
        Assert.NotEqual(PasswordVerificationResult.Failed, _hasher.VerifyHashedPassword(_user, _user.PasswordHash, "NewTestPass123!"));
        Assert.Equal(PasswordVerificationResult.Failed, _hasher.VerifyHashedPassword(_user, _user.PasswordHash, "OldTestPass123!"));
        _unit.Verify(u => u.SaveChanges(), Times.Once());
    }
}
