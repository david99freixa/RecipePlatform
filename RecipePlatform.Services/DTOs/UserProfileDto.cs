namespace RecipePlatform.Services.DTOs;

public class UserProfileDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}