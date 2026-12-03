using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;

namespace RecipePlatform.WebAPI.Controllers;

[ApiController]
[Route("api/admin/recipes")]
[Authorize(Roles = "Admin")]
public class AdminRecipesController : ControllerBase
{
    private readonly IRecipeService _recipeService;
    private readonly IRecipeRevisionService _revisionService;

    public AdminRecipesController(
        IRecipeService recipeService,
        IRecipeRevisionService revisionService)
    {
        _recipeService = recipeService;
        _revisionService = revisionService;
    }

    // GET: api/admin/recipes/pending
    // Lista as receitas pendentes com os seus detalhes
    [HttpGet("pending")]
    public IActionResult GetPending()
    {
        var recipes = _recipeService.GetPending();

        var result = recipes.Select(recipe => new RecipeDetailsDto
        {
            Id = recipe.Id,
            Title = recipe.Title,
            ImageUrl = recipe.ImageUrl,
            Description = recipe.Description,
            AuthorName = recipe.Author.Name,
            DurationInMinutes = recipe.DurationInMinutes,
            Difficulty = recipe.Difficulty.ToString(),

            Categories = recipe.Categories
                .Select(category => category.Title)
                .ToList(),

            Ingredients = recipe.RecipeIngredients
                .Select(item => new RecipeIngredientResponseDto
                {
                    Name = item.Ingredient.Title,
                    Quantity = item.Quantity,
                    Unit = item.Unit.ToString()
                }).ToList(),

            Steps = recipe.Steps
                .OrderBy(step => step.Order)
                .Select(step => new RecipeStepResponseDto
                {
                    Order = step.Order,
                    Title = step.Title,
                    Description = step.Description
                }).ToList()
        }).ToList();

        return Ok(result);
    }

    // POST: api/admin/recipes/1/approve
    // Aprova uma receita pendente
    [HttpPost("{id:int}/approve")]
    public IActionResult Approve(int id)
    {
        var approved = _recipeService.ApproveRecipe(id);

        if (!approved)
        {
            return NotFound(new
            {
                Message = "Receita pendente não encontrada."
            });
        }

        return Ok(new
        {
            Message = "Receita aprovada com sucesso."
        });
    }

    // POST: api/admin/recipes/1/reject
    // Rejeita uma receita e guarda o motivo
    [HttpPost("{id:int}/reject")]
    public IActionResult Reject(
        int id,
        [FromBody] RejectRecipeDto dto)
    {
        var rejected = _recipeService.RejectRecipe(
            id, dto.Reason);

        if (!rejected)
        {
            return NotFound(new
            {
                Message = "Receita pendente não encontrada."
            });
        }

        return Ok(new
        {
            Message = "Receita rejeitada com sucesso."
        });
    }


    // GET: api/admin/recipes/revisions/pending
    // Consultar as edições pendentes com os seus detalhes
    [HttpGet("revisions/pending")]
    public IActionResult GetPendingRevisions()
    {
        var revisions = _revisionService.GetPending();

        // Mapping: transformar revisões em DTOs de resposta
        var result = revisions.Select(revision =>
            new RecipeRevisionReviewDto
            {
                RevisionId = revision.Id,
                RecipeId = revision.RecipeId,

                Title = revision.Title,

                ImageUrl = revision.ImageUrl,
                Description = revision.Description,
                AuthorName = revision.Recipe.Author.Name,
                DurationInMinutes = revision.DurationInMinutes,
                Difficulty = revision.Difficulty.ToString(),

                Categories = revision.Categories
                    .Select(item => item.Category.Title)
                    .ToList(),

                Ingredients = revision.Ingredients
                    .Select(item => new RecipeIngredientResponseDto
                    {
                        Name = item.Ingredient.Title,
                        Quantity = item.Quantity,
                        Unit = item.Unit.ToString()
                    })
                    .ToList(),

                Steps = revision.Steps
                    .OrderBy(step => step.Order)
                    .Select(step => new RecipeStepResponseDto
                    {
                        Order = step.Order,
                        Title = step.Title,
                        Description = step.Description
                    })
                    .ToList()
            }).ToList();

        return Ok(result);
    }

    // POST: api/admin/recipes/revisions/1/approve
    // Aprovar a nova versão de uma receita
    [HttpPost("revisions/{revisionId:int}/approve")]
    public IActionResult ApproveRevision(int revisionId)
    {
        bool approved = _revisionService.Approve(revisionId);

        if (!approved)
        {
            return NotFound(new
            {
                Message = "Revisão pendente não encontrada."
            });
        }

        return Ok(new
        {
            Message = "Edição aprovada e receita atualizada."
        });
    }

    // POST: api/admin/recipes/revisions/1/reject
    // Rejeitar a edição sem alterar a receita pública
    [HttpPost("revisions/{revisionId:int}/reject")]
    public IActionResult RejectRevision(
        int revisionId,
        [FromBody] RejectRecipeDto dto)
    {
        bool rejected = _revisionService.Reject(
            revisionId, dto.Reason);

        if (!rejected)
        {
            return NotFound(new
            {
                Message = "Revisão pendente não encontrada."
            });
        }

        return Ok(new
        {
            Message = "Edição rejeitada. A receita original mantém-se."
        });
    }

    // GET: api/admin/recipes
    // Consultar todas as receitas da plataforma
    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok(_recipeService.GetAllForAdmin());
    }

    // GET: api/admin/recipes/1
    [HttpGet("{id:int}")]
    public IActionResult GetForEdit(int id)
    {
        var recipe = _recipeService.GetForAdminEdit(id);

        if (recipe == null)
        {
            return NotFound(new
            {
                Message = "Receita não encontrada."
            });
        }

        return Ok(recipe);
    }

    // PUT: api/admin/recipes/1
    [HttpPut("{id:int}")]
    public IActionResult Update(
        int id,
        [FromBody] SubmitRecipeDto dto)
    {
        try
        {
            if (!_recipeService.UpdateForAdmin(id, dto))
            {
                return NotFound(new
                {
                    Message = "Receita não encontrada."
                });
            }

            return Ok(new
            {
                Message = "Receita atualizada com sucesso."
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new
            {
                Message = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                Message = ex.Message
            });
        }
    }

    // DELETE: api/admin/recipes/1
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        if (!_recipeService.DeleteForAdmin(id))
        {
            return NotFound(new
            {
                Message = "Receita não encontrada."
            });
        }

        return Ok(new
        {
            Message = "Receita eliminada com sucesso."
        });
    }
}
