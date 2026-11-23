using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipePlatform.Services.Interfaces;
using System.Security.Claims;

namespace RecipePlatform.WebAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/favorites")]
public class FavoritesController : ControllerBase
{
    private readonly IFavoriteService _favoriteService;

    public FavoritesController(IFavoriteService favoriteService)
    {
        _favoriteService = favoriteService;
    }

    // Obter o ID do utilizador através do token JWT
    private int? GetUserId()
    {
        var value = User.FindFirst(
            ClaimTypes.NameIdentifier)?.Value;

        return int.TryParse(value, out int id) ? id : null;
    }

    // GET: api/favorites
    // Listar as receitas favoritas do utilizador
    [HttpGet]
    public IActionResult GetMine()
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        try
        {
            var favorites = _favoriteService.GetMine(userId.Value);

            return Ok(favorites);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    // POST: api/favorites/1
    // Adicionar uma receita aos favoritos
    [HttpPost("{recipeId:int}")]
    public IActionResult Add(int recipeId)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        try
        {
            int id = _favoriteService.Add(recipeId, userId.Value);

            return StatusCode(201, new
            {
                Id = id,
                RecipeId = recipeId,
                Message = "Receita adicionada aos favoritos."
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { Message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    // DELETE: api/favorites/1
    // Remover uma receita dos favoritos
    [HttpDelete("{recipeId:int}")]
    public IActionResult Remove(int recipeId)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        try
        {
            bool removed = _favoriteService.Remove(
                recipeId, userId.Value);

            if (!removed)
                return NotFound();

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
