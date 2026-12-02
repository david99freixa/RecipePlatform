using RecipePlatform.Domain.Enums;
using RecipePlatform.Domain.Interfaces;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using RecipePlatform.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace RecipePlatform.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher<User> _passwordHasher;

    public UserService(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IPasswordHasher<User> passwordHasher)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
    }

    // Verificar se o utilizador pode submeter receitas
    public bool CanSubmitRecipe(int userId)
    {
        if (userId <= 0)
            return false;

        var user = _userRepository.GetById(userId);

        return user != null && !user.IsBlocked;
    }

    // Listar utilizadores sem expor as passwords
    public List<AdminUserDto> GetAllForAdmin()
    {
        return _userRepository.GetAll()
            .OrderBy(user => user.Name)
            .Select(user => new AdminUserDto
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role.ToString(),
                IsBlocked = user.IsBlocked
            })
            .ToList();
    }

    // Bloquear ou desbloquear um utilizador
    public bool SetBlocked(int userId, bool blocked)
    {
        var user = _userRepository.GetById(userId);

        if (user == null)
            return false;

        // Não permitir bloquear contas de administrador
        if (user.Role == Role.Admin)
        {
            throw new InvalidOperationException(
                "Não é permitido alterar o bloqueio de administradores.");
        }

        user.IsBlocked = blocked;

        _userRepository.Update(user);
        _unitOfWork.SaveChanges();

        return true;
    }

    // Obter o utilizador e verificar se a conta está ativa
    private User GetActiveUser(int userId)
    {
        var user = _userRepository.GetById(userId);

        if (user == null || user.IsBlocked)
        {
            throw new UnauthorizedAccessException(
                "Conta inexistente ou bloqueada.");
        }

        return user;
    }

    // Consultar os dados pessoais
    public UserProfileDto GetProfile(int userId)
    {
        var user = GetActiveUser(userId);

        return new UserProfileDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email
        };
    }

    // Atualizar os dados pessoais
    public void UpdateProfile(int userId, UpdateProfileDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var user = GetActiveUser(userId);

        var name = dto.Name?.Trim() ?? "";
        var email = dto.Email?.Trim().ToLowerInvariant() ?? "";

        // Validar o nome
        if (string.IsNullOrWhiteSpace(name) || name.Length > 100)
        {
            throw new ArgumentException("Nome inválido.");
        }

        // Validar o email
        if (email.Length > 256 ||
            !new EmailAddressAttribute().IsValid(email))
        {
            throw new ArgumentException("Email inválido.");
        }

        // Verificar se o email pertence a outro utilizador
        var existingUser = _userRepository.GetUserByEmail(email);

        if (existingUser != null && existingUser.Id != userId)
        {
            throw new InvalidOperationException(
                "Este email já está registado.");
        }

        user.Name = name;
        user.Email = email;

        _userRepository.Update(user);
        _unitOfWork.SaveChanges();
    }

    // Alterar a password do utilizador
    public void ChangePassword(int userId, ChangePasswordDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        var user = GetActiveUser(userId);

        // Validar a password atual
        if (string.IsNullOrEmpty(dto.CurrentPassword))
        {
            throw new ArgumentException(
                "Introduza a password atual.");
        }

        // Validar a nova password
        if (string.IsNullOrWhiteSpace(dto.NewPassword) ||
            dto.NewPassword.Length < 8 ||
            dto.NewPassword.Length > 128)
        {
            throw new ArgumentException(
                "A password deve ter entre 8 e 128 caracteres.");
        }

        // Confirmar se a password atual está correta
        var result = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            dto.CurrentPassword);

        if (result == PasswordVerificationResult.Failed)
        {
            throw new ArgumentException(
                "A password atual está incorreta.");
        }

        // Guardar o hash da nova password
        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            dto.NewPassword);

        _userRepository.Update(user);
        _unitOfWork.SaveChanges();
    }
}