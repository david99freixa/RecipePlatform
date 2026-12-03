using System.Text.RegularExpressions;

namespace RecipePlatform.Services;

// Validação partilhada pela criação e edição de receitas.
internal static class RecipeImage
{
    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var url = value.Trim();

        if (url.Length <= 2048 &&
            (Regex.IsMatch(url, @"\A/images/recipes/[a-z0-9-]+\.webp\z") ||
             (Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
              uri.Scheme == Uri.UriSchemeHttps &&
              !string.IsNullOrEmpty(uri.Host) &&
              string.IsNullOrEmpty(uri.UserInfo) &&
              !url.Any(char.IsWhiteSpace) && !url.Contains('\\'))))
        {
            return url;
        }

        throw new ArgumentException("Indica um endereço de imagem HTTPS válido (máximo de 2048 caracteres).");
    }
}
