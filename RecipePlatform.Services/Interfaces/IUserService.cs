using RecipePlatform.Services.DTOs;

namespace RecipePlatform.Services.Interfaces;

public interface IUserService
{
    bool CanSubmitRecipe(int userId);

    List<AdminUserDto> GetAllForAdmin();

    bool SetBlocked(int userId, bool blocked);

    // Consultar os dados pessoais do utilizador
    UserProfileDto GetProfile(int userId);

    // Atualizar o nome e email do utilizador
    void UpdateProfile(int userId, UpdateProfileDto dto);

    // Alterar a password do utilizador
    void ChangePassword(int userId, ChangePasswordDto dto);
}