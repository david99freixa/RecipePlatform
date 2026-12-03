namespace RecipePlatform.Services.DTOs;

public class AdminRecipeDto : RecipeSummaryDto
{
    public string Status { get; set; } = string.Empty;

    public string? RejectionReason { get; set; }
}