
using RecipePlatform.Domain.Enums;

namespace RecipePlatform.Services.DTOs;

public class RecipeIngredientInputDto
{
    // Nome escrito pelo utilizador
    public string Name { get; set; } = string.Empty;

    // Quantidade necessária para a receita
    public double Quantity { get; set; }

    // Unidade de medida: gramas, unidades, litros, etc.
    public IngredientUnit Unit { get; set; }
}
