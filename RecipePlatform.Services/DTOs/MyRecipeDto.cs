namespace RecipePlatform.Services.DTOs;

public class MyRecipeDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public string Description { get; set; } = string.Empty;

    public int DurationInMinutes { get; set; }

    public string Difficulty { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? RejectionReason { get; set; }

    public DateTime? ReviewedAt { get; set; }

    // Estado da última alteração submetida
    public string? LatestRevisionStatus { get; set; }

    // Motivo da rejeição da última alteração
    public string? LatestRevisionRejectionReason { get; set; }

    // Data da decisão sobre a última alteração
    public DateTime? LatestRevisionReviewedAt { get; set; }

}

