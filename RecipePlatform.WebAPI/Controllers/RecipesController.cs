using Microsoft.AspNetCore.Mvc;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace RecipePlatform.WebAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RecipesController : ControllerBase // Serve para gerir as receitas na API
{
    private readonly IRecipeService _recipeService;

    public RecipesController(IRecipeService recipeService)
    {
        _recipeService = recipeService;
    }

    [HttpGet]
    public ActionResult<List<RecipeSummaryDto>> GetApprovedRecipes(
        [FromQuery] RecipeSearchDto filters)
    {
        try
        {
            // Enviar os filtros recebidos para o Service
            var recipes = _recipeService.SearchApproved(filters);

            // Mapping: transformar as receitas em DTOs
            var result = recipes.Select(recipe =>
                new RecipeSummaryDto
                {
                    Id = recipe.Id,
                    Title = recipe.Title,
                    ImageUrl = recipe.ImageUrl,
                    AuthorName = recipe.Author.Name,
                    DurationInMinutes = recipe.DurationInMinutes,
                    Difficulty = recipe.Difficulty.ToString()
                }).ToList();

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            // Devolver 400 se os filtros forem inválidos
            return BadRequest(new { Message = ex.Message });
        }
    }


    // GET: api/recipes/categories
    // Devolve as categorias para os filtros do Angular
    [HttpGet("categories")]
    public IActionResult GetCategories()
    {
        var categories = _recipeService.GetCategories();

        // Devolver apenas o ID e o nome
        var result = categories.Select(category => new
        {
            category.Id,
            Name = category.Title
        }).ToList();

        return Ok(result);
    }


    // GET: api/recipes/mine
    // Consultar as receitas e o estado das últimas alterações
    [Authorize]
    [HttpGet("mine")]
    public ActionResult<List<MyRecipeDto>> GetMyRecipes()
    {
        // Identificar o utilizador através do JWT
        var userId = User.FindFirst(
            ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userId, out int authorId))
        {
            return Unauthorized();
        }

        // Consultar apenas as receitas deste autor
        var recipes = _recipeService.GetMyRecipes(authorId);

        var result = recipes.Select(recipe =>
        {
            // Obter a última revisão da receita
            var latestRevision = recipe.Revisions
                .OrderByDescending(revision => revision.Id)
                .FirstOrDefault();

            return new MyRecipeDto
            {
                Id = recipe.Id,
                Title = recipe.Title,
                ImageUrl = recipe.ImageUrl,
                Description = recipe.Description,
                DurationInMinutes = recipe.DurationInMinutes,
                Difficulty = recipe.Difficulty.ToString(),

                // Estado da receita original
                Status = recipe.Status.ToString(),
                RejectionReason = recipe.RejectionReason,
                ReviewedAt = recipe.ReviewedAt,

                // Estado da última alteração
                LatestRevisionStatus =
                    latestRevision?.Status.ToString(),

                LatestRevisionRejectionReason =
                    latestRevision?.RejectionReason,

                LatestRevisionReviewedAt =
                    latestRevision?.ReviewedAt
            };

        }).ToList();

        return Ok(result);
    }

    // GET: api/recipes/mine/{id}
    // Consultar os detalhes de uma receita do próprio utilizador
    [Authorize]
    [HttpGet("mine/{id:int}")]
    public ActionResult<RecipeDetailsDto> GetMyRecipeById(int id)
    {
        // Identificar o autor através do token JWT
        var userId = User.FindFirst(
            ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userId, out int authorId))
        {
            return Unauthorized();
        }

        // Consultar a receita, confirmando que pertence ao autor
        var recipe = _recipeService.GetMyRecipeByIdWithDetails(
            id, authorId);

        if (recipe == null)
        {
            return NotFound();
        }

        // Transformar a receita no DTO já utilizado nos detalhes
        var result = new RecipeDetailsDto
        {
            Id = recipe.Id,
            AuthorId = recipe.AuthorId,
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
                }).ToList(),

            Comments = recipe.Comments
                .OrderByDescending(comment => comment.CreatedAt)
                .Select(comment => new RecipeCommentResponseDto
                {
                    Id = comment.Id,
                    UserId = comment.UserId,
                    AuthorName = comment.User.Name,
                    Text = comment.Text,
                    CreatedAt = comment.CreatedAt
                }).ToList(),

            RatingCount = recipe.Ratings.Count,

            AverageRating = recipe.Ratings.Count == 0
                ? null
                : Math.Round(recipe.Ratings.Average(r => r.Value), 1)
        };

        return Ok(result);
    }


    [HttpGet("{id:int}")]
    public ActionResult<RecipeDetailsDto> GetById(int id)
    {
        var recipe = _recipeService.GetApprovedByIdWithDetails(id);

        if (recipe == null)
        {
            return NotFound();
        }

        var result = new RecipeDetailsDto
        {
            Id = recipe.Id,
            AuthorId = recipe.AuthorId,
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
               }).ToList(),


            Comments = recipe.Comments
                .OrderByDescending(comment => comment.CreatedAt)
                 .Select(comment => new RecipeCommentResponseDto
                 {
                     Id = comment.Id,
                     UserId = comment.UserId,
                     AuthorName = comment.User.Name,
                     Text = comment.Text,
                     CreatedAt = comment.CreatedAt
                 }).ToList(),

            RatingCount = recipe.Ratings.Count,

            AverageRating = recipe.Ratings.Count == 0
               ? null
               : Math.Round(recipe.Ratings.Average(r => r.Value), 1)
        };

        return Ok(result);
    }


    // POST: api/recipes
    // Permite a um utilizador autenticado submeter uma receita
    [Authorize]
    [HttpPost]
    public IActionResult SubmitRecipe(
        [FromBody] SubmitRecipeDto dto)
    {
        // Obtém o ID do utilizador através do token JWT
        var userId = User.FindFirst(
            ClaimTypes.NameIdentifier)?.Value;

        // Confirma que o ID do utilizador é válido
        if (!int.TryParse(userId, out int authorId))
        {
            return Unauthorized();
        }

        try
        {
            // Valida e guarda a receita com estado Pending
            int recipeId = _recipeService.SubmitRecipe(
                dto, authorId);

            // Devolve o ID e confirma a criação da receita
            return StatusCode(201, new
            {
                Id = recipeId,
                Status = "Pending",
                Message = "Receita submetida para aprovação."
            });
        }
        catch (ArgumentException ex)
        {
            // Devolve 400 se os dados da receita forem inválidos
            return BadRequest(new { Message = ex.Message });
        }
        catch (InvalidOperationException)
        {
            // Impede a submissão por utilizadores bloqueados
            return Forbid();
        }
    }

    // DELETE: api/recipes/mine/1
    [Authorize]
    [HttpDelete("mine/{id:int}")]
    public IActionResult DeleteMyRecipe(int id)
    {
        // Identificar o autor através do JWT
        var userId = User.FindFirst(
            ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userId, out int authorId))
        {
            return Unauthorized();
        }

        try
        {
            if (!_recipeService.DeleteForAuthor(id, authorId))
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
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                Message = ex.Message
            });
        }
    }
}
