using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using System.Security.Claims;

namespace RecipePlatform.WebAPI.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly IUserService _userService;

    public ProfileController(IUserService userService)
    {
        _userService = userService;
    }

    // Obter o ID do utilizador através do token JWT
    private int GetUserId()
    {
        var value = User.FindFirst(
            ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(value, out int userId) || userId <= 0)
        {
            throw new UnauthorizedAccessException(
                "Utilizador não autenticado.");
        }

        return userId;
    }

    // GET: api/profile
    // Consultar os dados pessoais
    [HttpGet]
    public IActionResult GetProfile()
    {
        try
        {
            var profile = _userService.GetProfile(GetUserId());

            return Ok(profile);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    // PUT: api/profile
    // Atualizar o nome e email
    [HttpPut]
    public IActionResult UpdateProfile(UpdateProfileDto dto)
    {
        try
        {
            _userService.UpdateProfile(GetUserId(), dto);

            return Ok(new
            {
                message = "Dados pessoais atualizados."
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    // PUT: api/profile/password
    // Alterar a password
    [HttpPut("password")]
    public IActionResult ChangePassword(ChangePasswordDto dto)
    {
        try
        {
            _userService.ChangePassword(GetUserId(), dto);

            return Ok(new
            {
                message = "Password alterada com sucesso."
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }
}