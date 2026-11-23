using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using System.Security.Claims;

namespace RecipePlatform.WebAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/recipes/{recipeId:int}/ratings")]
public class RatingsController : ControllerBase
{
    private readonly IRatingService _ratingService;

    public RatingsController(IRatingService ratingService)
    {
        _ratingService = ratingService;
    }

    // POST: api/recipes/1/ratings
    // Permite avaliar uma receita autenticando pelo JWT
    [HttpPost]
    public IActionResult Create(
        int recipeId,
        [FromBody] RatingInputDto dto)
    {
        // Obtém o ID do utilizador autenticado
        var userIdValue = User.FindFirst(
            ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdValue, out int userId))
        {
            return Unauthorized();
        }

        try
        {
            // Valida e guarda a avaliação
            int ratingId = _ratingService.Create(
                recipeId, userId, dto.Value);

            return StatusCode(201, new
            {
                Id = ratingId,
                Value = dto.Value,
                Message = "Avaliação criada com sucesso."
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Message = ex.Message });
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
}
