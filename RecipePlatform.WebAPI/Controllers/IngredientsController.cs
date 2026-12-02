using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipePlatform.Services.Interfaces;

namespace RecipePlatform.WebAPI.Controllers;

[ApiController]
[Route("api/ingredients")]
[Authorize]
public class IngredientsController : ControllerBase
{
    private readonly IIngredientService _ingredientService;

    public IngredientsController(
        IIngredientService ingredientService)
    {
        _ingredientService = ingredientService;
    }

    // GET: api/ingredients/validated
    [HttpGet("validated")]
    public IActionResult GetValidated()
    {
        return Ok(_ingredientService.GetValidated());
    }
}