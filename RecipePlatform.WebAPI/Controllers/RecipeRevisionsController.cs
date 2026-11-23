using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using System.Security.Claims;

namespace RecipePlatform.WebAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/recipes/{recipeId:int}/revisions")]
public class RecipeRevisionsController : ControllerBase
{
    private readonly IRecipeRevisionService _revisionService;

    public RecipeRevisionsController(
        IRecipeRevisionService revisionService)
    {
        _revisionService = revisionService;
    }

    // POST: api/recipes/1/revisions
    // Submeter alterações de uma receita já aprovada
    [HttpPost]
    public IActionResult Submit(
        int recipeId, [FromBody] SubmitRecipeDto dto)
    {
        // Obter o autor através do JWT
        var value = User.FindFirst(
            ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(value, out int authorId))
            return Unauthorized();

        try
        {
            // Criar a revisão sem alterar a receita pública
            int revisionId = _revisionService.Submit(
                recipeId, authorId, dto);

            return StatusCode(201, new
            {
                RevisionId = revisionId,
                RecipeId = recipeId,
                Status = "Pending",
                Message = "Edição submetida para aprovação."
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
