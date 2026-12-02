using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipePlatform.Services.Interfaces;

namespace RecipePlatform.WebAPI.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = "Admin")]
public class AdminUsersController : ControllerBase
{
    private readonly IUserService _userService;

    public AdminUsersController(IUserService userService)
    {
        _userService = userService;
    }

    // GET: api/admin/users
    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok(_userService.GetAllForAdmin());
    }

    // PUT: api/admin/users/1/block
    [HttpPut("{id:int}/block")]
    public IActionResult Block(int id)
    {
        return ChangeBlockStatus(id, true);
    }

    // PUT: api/admin/users/1/unblock
    [HttpPut("{id:int}/unblock")]
    public IActionResult Unblock(int id)
    {
        return ChangeBlockStatus(id, false);
    }

    // Aplicar a alteração e devolver o resultado
    private IActionResult ChangeBlockStatus(int id, bool blocked)
    {
        try
        {
            bool updated = _userService.SetBlocked(id, blocked);

            if (!updated)
            {
                return NotFound(new
                {
                    message = "Utilizador não encontrado."
                });
            }

            return Ok(new
            {
                message = blocked
                    ? "Utilizador bloqueado."
                    : "Utilizador desbloqueado."
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}