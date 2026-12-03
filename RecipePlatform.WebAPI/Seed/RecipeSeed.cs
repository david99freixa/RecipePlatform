using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RecipePlatform.Data;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using System.Security.Cryptography;

namespace RecipePlatform.WebAPI.Seed;

public static class RecipeSeed
{
    // Estrutura auxiliar para organizar as receitas de exemplo
    private sealed record RecipeExample(
        string Title,
        string Description,
        int Minutes,
        Difficulty Difficulty,
        string[] Categories,
        (string Name, double Quantity, IngredientUnit Unit)[] Ingredients,
        (string Title, string Description)[] Steps);

    public static async Task InitializeAsync(
        ApplicationContext context,
        IPasswordHasher<User> passwordHasher)
    {
        // 1. Criar três autores fictícios, se ainda não existirem
        var authorData = new[]
        {
            ("Ana Martins", "ana.seed@recipeplatform.example"),
            ("Bruno Costa", "bruno.seed@recipeplatform.example"),
            ("Carla Silva", "carla.seed@recipeplatform.example")
        };

        // Verificar se os autores de demonstração já foram criados
        var seedEmails = authorData
            .Select(author => author.Item2)
            .ToArray();

        var existingSeedAuthors = await context.Users
            .CountAsync(user => seedEmails.Contains(user.Email));

        // A existência dos três autores indica que o Seed já foi executado
        if (existingSeedAuthors == seedEmails.Length)
        {
            return;
        }

        var authors = new List<User>();

        foreach (var (name, email) in authorData)
        {
            var user = await context.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
            {
                user = new User
                {
                    Name = name,
                    Email = email,
                    Role = Role.User,
                    IsBlocked = false
                };

                // Password aleatória: contas apenas para demonstração
                var randomPassword = Convert.ToBase64String(
                    RandomNumberGenerator.GetBytes(32));

                user.PasswordHash = passwordHasher.HashPassword(
                    user, randomPassword);

                context.Users.Add(user);
            }

            authors.Add(user);
        }

        // 2. Carregar categorias e ingredientes existentes
        var categories = (await context.Categories.ToListAsync())
            .GroupBy(c => c.Title.Trim(),
                StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(),
                StringComparer.OrdinalIgnoreCase);

        var ingredients = (await context.Ingredients.ToListAsync())
            .GroupBy(i => i.Title.Trim(),
                StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(),
                StringComparer.OrdinalIgnoreCase);

        // Reutilizar ou criar uma categoria
        Category GetCategory(string name)
        {
            if (categories.TryGetValue(name, out var existing))
                return existing;

            var category = new Category { Title = name };
            context.Categories.Add(category);
            categories.Add(name, category);
            return category;
        }

        // Reutilizar ou criar um ingrediente de demonstração
        Ingredient GetIngredient(string name)
        {
            if (ingredients.TryGetValue(name, out var existing))
            {
                existing.IsValidated = true;
                return existing;
            }

            var ingredient = new Ingredient
            {
                Title = name,
                IsValidated = true
            };

            context.Ingredients.Add(ingredient);
            ingredients.Add(name, ingredient);

            return ingredient;
        }

        // 3. Definir as dez receitas de demonstração
        var examples = new RecipeExample[]
        {
            new(
                "Panquecas de Aveia",
                "Panquecas simples e nutritivas para o pequeno-almoço.",
                20, Difficulty.Easy,
                ["Pequeno-almoço", "Vegetariano"],
                [
                    ("Aveia", 120, IngredientUnit.Grams),
                    ("Leite", 200, IngredientUnit.Milliliters),
                    ("Ovos", 2, IngredientUnit.Units),
                    ("Banana", 1, IngredientUnit.Units)
                ],
                [
                    ("Preparar a banana e os ovos", "Esmagar a banana e misturar com os ovos."),
                    ("Preparar a massa", "Juntar a aveia e o leite até obter uma massa."),
                    ("Cozinhar as panquecas", "Cozinhar pequenas porções numa frigideira.")
                ]
            ),
            new(
                "Massa com Atum e Tomate",
                "Massa rápida com atum e molho de tomate.",
                25, Difficulty.Easy,
                ["Massas", "Peixe"],
                [
                    ("Massa", 250, IngredientUnit.Grams),
                    ("Atum", 150, IngredientUnit.Grams),
                    ("Tomate", 2, IngredientUnit.Units),
                    ("Azeite", 20, IngredientUnit.Milliliters)
                ],
                [
                    ("Cozer a massa", "Cozer a massa em água."),
                    ("Preparar o molho de atum", "Refogar o tomate com azeite e juntar o atum."),
                    ("Envolver e servir", "Misturar a massa com o molho e servir.")
                ]
            ),
            new(
                "Sopa de Legumes",
                "Sopa caseira com legumes variados.",
                40, Difficulty.Easy,
                ["Sopas", "Vegetariano"],
                [
                    ("Batata", 300, IngredientUnit.Grams),
                    ("Cenoura", 200, IngredientUnit.Grams),
                    ("Courgette", 200, IngredientUnit.Grams),
                    ("Água", 1, IngredientUnit.Liters)
                ],
                [
                    ("Preparar os legumes", "Descascar e cortar os legumes."),
                    ("Cozer os legumes", "Cozer os legumes em água até ficarem macios."),
                    ("Triturar a sopa", "Triturar até obter uma sopa cremosa.")
                ]
            ),
            new(
                "Arroz de Frango",
                "Arroz de frango tradicional e saboroso.",
                50, Difficulty.Medium,
                ["Carnes"],
                [
                    ("Arroz", 250, IngredientUnit.Grams),
                    ("Frango", 500, IngredientUnit.Grams),
                    ("Cebola", 1, IngredientUnit.Units),
                    ("Água", 700, IngredientUnit.Milliliters)
                ],
                [
                    ("Preparar o frango e a cebola", "Cortar o frango e picar a cebola."),
                    ("Cozinhar o frango", "Cozinhar o frango com a cebola."),
                    ("Cozer o arroz", "Juntar arroz e água e deixar cozinhar.")
                ]
            ),
            new(
                "Omelete de Espinafres",
                "Omelete leve com espinafres frescos.",
                15, Difficulty.Easy,
                ["Vegetariano", "Pequeno-almoço"],
                [
                    ("Ovos", 3, IngredientUnit.Units),
                    ("Espinafres", 80, IngredientUnit.Grams),
                    ("Leite", 30, IngredientUnit.Milliliters)
                ],
                [
                    ("Preparar os ovos", "Bater os ovos com o leite."),
                    ("Saltear os espinafres", "Saltear ligeiramente os espinafres."),
                    ("Cozinhar a omelete", "Juntar os ovos e cozinhar dos dois lados.")
                ]
            ),
            new(
                "Bolo de Iogurte",
                "Bolo fofo e simples para acompanhar o chá.",
                45, Difficulty.Easy,
                ["Sobremesas"],
                [
                    ("Iogurte", 125, IngredientUnit.Grams),
                    ("Farinha", 250, IngredientUnit.Grams),
                    ("Açúcar", 180, IngredientUnit.Grams),
                    ("Ovos", 3, IngredientUnit.Units)
                ],
                [
                    ("Preparar a mistura base", "Misturar o iogurte com os ovos e o açúcar."),
                    ("Adicionar a farinha", "Acrescentar a farinha e envolver."),
                    ("Levar ao forno", "Colocar numa forma e levar ao forno.")
                ]
            ),
            new(
                "Salada de Grão",
                "Salada fresca de grão-de-bico e legumes.",
                15, Difficulty.Easy,
                ["Saladas", "Vegetariano"],
                [
                    ("Grão-de-bico", 300, IngredientUnit.Grams),
                    ("Tomate", 2, IngredientUnit.Units),
                    ("Pepino", 1, IngredientUnit.Units),
                    ("Azeite", 20, IngredientUnit.Milliliters)
                ],
                [
                    ("Preparar o grão-de-bico", "Escorrer e lavar o grão-de-bico cozido."),
                    ("Cortar os legumes", "Cortar o tomate e o pepino."),
                    ("Temperar a salada", "Misturar tudo e temperar com azeite.")
                ]
            ),
            new(
                "Salmão no Forno",
                "Salmão assado com batata e limão.",
                40, Difficulty.Medium,
                ["Peixe"],
                [
                    ("Salmão", 400, IngredientUnit.Grams),
                    ("Batata", 400, IngredientUnit.Grams),
                    ("Limão", 1, IngredientUnit.Units),
                    ("Azeite", 25, IngredientUnit.Milliliters)
                ],
                [
                    ("Preparar as batatas", "Cortar as batatas e colocar num tabuleiro."),
                    ("Temperar o salmão", "Juntar o salmão, o limão e o azeite."),
                    ("Assar no forno", "Levar ao forno até o peixe estar cozinhado.")
                ]
            ),
            new(
                "Creme de Abóbora",
                "Creme de abóbora suave e reconfortante.",
                35, Difficulty.Easy,
                ["Sopas", "Vegetariano"],
                [
                    ("Abóbora", 500, IngredientUnit.Grams),
                    ("Cenoura", 150, IngredientUnit.Grams),
                    ("Cebola", 1, IngredientUnit.Units),
                    ("Água", 800, IngredientUnit.Milliliters)
                ],
                [
                    ("Preparar os legumes", "Cortar a abóbora, a cenoura e a cebola."),
                    ("Cozer os ingredientes", "Cozer os ingredientes em água."),
                    ("Triturar o creme", "Triturar até obter um creme homogéneo.")
                ]
            ),
            new(
                "Tostas de Abacate",
                "Tostas rápidas de abacate e tomate.",
                10, Difficulty.Easy,
                ["Lanches", "Vegetariano"],
                [
                    ("Pão", 2, IngredientUnit.Units),
                    ("Abacate", 1, IngredientUnit.Units),
                    ("Tomate", 1, IngredientUnit.Units)
                ],
                [
                    ("Tostar o pão", "Tostar as fatias de pão."),
                    ("Preparar o abacate", "Esmagar o abacate e espalhar no pão."),
                    ("Finalizar as tostas", "Adicionar o tomate cortado e servir.")
                ]
            )
        };

        // 4. Criar as receitas e respetivos dados relacionados
        for (int i = 0; i < examples.Length; i++)
        {
            var example = examples[i];
            var author = authors[i % authors.Count];

            // Impedir que a seed duplique receitas ao reiniciar
            bool exists = await context.Recipes.AnyAsync(recipe =>
                recipe.Title == example.Title &&
                recipe.Author.Email == author.Email);

            if (exists)
                continue;

            var recipe = new Recipe
            {
                Title = example.Title,
                ImageUrl = example.Title switch
                {
                    "Panquecas de Aveia" => "/images/recipes/panquecas-de-aveia.webp",
                    "Massa com Atum e Tomate" => "/images/recipes/massa-com-atum-e-tomate.webp",
                    "Sopa de Legumes" => "/images/recipes/sopa-de-legumes.webp",
                    "Arroz de Frango" => "/images/recipes/arroz-de-frango.webp",
                    "Omelete de Espinafres" => "/images/recipes/omelete-de-espinafres.webp",
                    "Bolo de Iogurte" => "/images/recipes/bolo-de-iogurte.webp",
                    "Salada de Grão" => "/images/recipes/salada-de-grao.webp",
                    "Salmão no Forno" => "/images/recipes/salmao-no-forno.webp",
                    "Creme de Abóbora" => "/images/recipes/creme-de-abobora.webp",
                    "Tostas de Abacate" => "/images/recipes/tostas-de-abacate.webp",
                    _ => null
                },
                Description = example.Description,
                DurationInMinutes = example.Minutes,
                Difficulty = example.Difficulty,
                Author = author,
                Status = Status.Approved,
                ReviewedAt = DateTime.UtcNow
            };

            // Associar categorias
            foreach (var name in example.Categories)
                recipe.Categories.Add(GetCategory(name));

            // Associar ingredientes e respetivas quantidades
            foreach (var item in example.Ingredients)
            {
                recipe.RecipeIngredients.Add(new RecipeIngredient
                {
                    Ingredient = GetIngredient(item.Name),
                    Quantity = item.Quantity,
                    Unit = item.Unit
                });
            }

            // Criar os passos com título, descrição e ordem
            for (int order = 0; order < example.Steps.Length; order++)
            {
                recipe.Steps.Add(new Step
                {
                    Title = example.Steps[order].Title,
                    Description = example.Steps[order].Description,
                    Order = order + 1
                });
            }

            // Dois utilizadores deixam comentários e avaliações
            var first = authors[(i + 1) % authors.Count];
            var second = authors[(i + 2) % authors.Count];

            recipe.Comments.Add(new Comment
            {
                User = first,
                Text = "Receita simples e bem explicada.",
                CreatedAt = DateTime.UtcNow
            });

            recipe.Comments.Add(new Comment
            {
                User = second,
                Text = "Gostei dos ingredientes e da preparação.",
                CreatedAt = DateTime.UtcNow
            });

            recipe.Ratings.Add(new Rating
            {
                User = first,
                Value = 5
            });

            recipe.Ratings.Add(new Rating
            {
                User = second,
                Value = 4
            });

            // Guardar a receita nos favoritos de um utilizador
            recipe.Favorites.Add(new Favorite
            {
                User = first
            });

            context.Recipes.Add(recipe);
        }

        // 5. Guardar tudo em conjunto
        await context.SaveChangesAsync();
    }

    public static async Task SeedDemoUsersAsync(
        ApplicationContext context,
        IPasswordHasher<User> passwordHasher)
    {
        var demoAccounts = new[]
        {
            new
            {
                Name = "Administrador Demo",
                Email = "admin.demo@recipeplatform.example",
                Password = "AdminDemo2026!",
                Role = Role.Admin
            },
            new
            {
                Name = "Utilizador Demo",
                Email = "user.demo@recipeplatform.example",
                Password = "UserDemo2026!",
                Role = Role.User
            }
        };

        foreach (var account in demoAccounts)
        {
            bool exists = await context.Users.AnyAsync(
                user => user.Email == account.Email);

            if (exists)
                continue;

            var user = new User
            {
                Name = account.Name,
                Email = account.Email,
                Role = account.Role,
                IsBlocked = false
            };

            user.PasswordHash = passwordHasher.HashPassword(
                user, account.Password);

            context.Users.Add(user);
        }

        await context.SaveChangesAsync();
    }
}
