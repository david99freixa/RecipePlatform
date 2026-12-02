using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RecipePlatform.Services.DTOs;
using RecipePlatform.Services.Interfaces;

namespace RecipePlatform.WebAPI.Controllers;

[ApiController]
[Route("api/admin/ingredients")]
[Authorize(Roles = "Admin")]
public class AdminIngredientsController : ControllerBase
{
    private readonly IIngredientService _ingredientService;

    public AdminIngredientsController(
        IIngredientService ingredientService)
    {
        _ingredientService = ingredientService;
    }

    // GET: api/admin/ingredients
    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok(_ingredientService.GetAll());
    }

    // POST: api/admin/ingredients
    [HttpPost]
    public IActionResult Create(CreateIngredientDto dto)
    {
        try
        {
            var ingredient = _ingredientService.Create(dto);

            return StatusCode(201, ingredient);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // PUT: api/admin/ingredients/1/validate
    [HttpPut("{id:int}/validate")]
    public IActionResult Validate(int id)
    {
        var validated = _ingredientService.Validate(id);

        if (!validated)
        {
            return NotFound(new
            {
                message = "Ingrediente não encontrado."
            });
        }

        return Ok(new
        {
            message = "Ingrediente validado com sucesso."
        });
    }

    // PUT: api/admin/ingredients/32/title
    [HttpPut("{id:int}/title")]
    public IActionResult Rename(int id, CreateIngredientDto dto)
    {
        try
        {
            if (!_ingredientService.Rename(id, dto))
            {
                return NotFound(new
                {
                    message = "Ingrediente não encontrado."
                });
            }

            return Ok(new
            {
                message = "Nome do ingrediente corrigido."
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
    }

    // DELETE: api/admin/ingredients/32
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        try
        {
            if (!_ingredientService.Delete(id))
            {
                return NotFound(new
                {
                    message = "Ingrediente não encontrado."
                });
            }

            return Ok(new
            {
                message = "Ingrediente eliminado com sucesso."
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // POST: api/admin/ingredients/32/merge/8
    [HttpPost("{sourceId:int}/merge/{targetId:int}")]
    public IActionResult Merge(int sourceId, int targetId)
    {
        try
        {
            if (!_ingredientService.Merge(sourceId, targetId))
            {
                return NotFound(new
                {
                    message = "Ingrediente não encontrado."
                });
            }

            return Ok(new
            {
                message = "Ingredientes fundidos com sucesso."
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
    }
}