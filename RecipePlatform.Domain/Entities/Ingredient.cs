using System;
using System.Collections.Generic;
using System.Text;

namespace RecipePlatform.Domain.Entities;

public class Ingredient
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    // Indica se o ingrediente foi validado
    public bool IsValidated { get; set; } = false;

    public List<RecipeIngredient> RecipeIngredients { get; set; } = new(); 
}
