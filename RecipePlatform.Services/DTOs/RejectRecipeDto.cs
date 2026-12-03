using System.ComponentModel.DataAnnotations;

namespace RecipePlatform.Services.DTOs;

public class RejectRecipeDto
{
    // O administrador deve justificar a rejeição
    [Required(ErrorMessage = "Indica o motivo da rejeição.")]
    public string? Reason { get; set; }
}