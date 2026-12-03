using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RecipePlatform.Data;
using RecipePlatform.Data.Repositories;
using RecipePlatform.Domain.Entities;
using RecipePlatform.Domain.Enums;
using Xunit;

namespace RecipePlatform.Tests.Repositories;

// Testes de integração da DAL: cada teste usa uma base de dados isolada.
public class RepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ApplicationContext _context;
    private readonly UnitOfWork _unit;
    private readonly RecipeRepository _recipes;
    private readonly UserRepository _users;

    public RepositoryTests()
    {
        // A base de dados existe apenas enquanto esta ligação estiver aberta.
        _connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        _connection.Open();
        var options = new DbContextOptionsBuilder<ApplicationContext>()
            .UseSqlite(_connection).Options;
        _context = new ApplicationContext(options);
        _context.Database.EnsureCreated();
        _unit = new UnitOfWork(_context);
        _recipes = new RecipeRepository(_context);
        _users = new UserRepository(_context);
    }

    private User AddUser(string email = "author@example.test")
    {
        var user = new User { Name = "Autor de teste", Email = email, PasswordHash = "hash-ficticio" };
        _users.Create(user);
        _unit.SaveChanges();
        return user;
    }

    private Recipe AddRecipe(User author, Status status, string title = "Receita de teste", int duration = 20)
    {
        var recipe = new Recipe { AuthorId = author.Id, Title = title, Description = "Preparação", Status = status, DurationInMinutes = duration, Difficulty = Difficulty.Easy };
        _recipes.Create(recipe);
        _unit.SaveChanges();
        return recipe;
    }

    [Fact]
    public void GenericRepository_CreateUpdateDelete_PersistsChanges()
    {
        var repository = new Repository<Ingredient>(_context);
        var ingredient = new Ingredient { Title = "Ovos" };
        repository.Create(ingredient);
        _unit.SaveChanges();
        var id = ingredient.Id;
        _context.ChangeTracker.Clear();
        var stored = Assert.Single(repository.GetAll());
        Assert.Equal(id, stored.Id);
        stored.Title = "Ovos frescos";
        repository.Update(stored);
        _unit.SaveChanges();
        _context.ChangeTracker.Clear();
        Assert.Equal("Ovos frescos", repository.GetById(id)!.Title);
        Assert.NotNull(repository.Delete(id));
        _unit.SaveChanges();
        _context.ChangeTracker.Clear();
        Assert.Null(repository.GetById(id));
        Assert.Null(repository.Delete(id));
    }

    [Fact]
    public void UserRepository_GetUserByEmail_ReturnsCorrectUser()
    {
        var user = AddUser();
        AddUser("other@example.test");
        _context.ChangeTracker.Clear();
        Assert.Equal(user.Id, _users.GetUserByEmail(user.Email)!.Id);
        Assert.Null(_users.GetUserByEmail("missing@example.test"));
    }

    [Fact]
    public void UserRepository_DuplicateEmail_IsRejectedByDatabase()
    {
        AddUser();
        _users.Create(new User { Name = "Duplicado", Email = "author@example.test", PasswordHash = "hash-ficticio" });
        Assert.Throws<DbUpdateException>(() => _unit.SaveChanges());
    }

    [Fact]
    public void RecipeRepository_GetApproved_ExcludesOtherStatuses()
    {
        var author = AddUser();
        var approved = AddRecipe(author, Status.Approved);
        AddRecipe(author, Status.Pending);
        AddRecipe(author, Status.Rejected);
        _context.ChangeTracker.Clear();
        Assert.Equal(approved.Id, Assert.Single(_recipes.GetApproved()).Id);
        Assert.Single(_recipes.GetPending());
        Assert.Equal(3, _recipes.GetAllForAdmin().Count);
    }

    [Fact]
    public void RecipeRepository_SearchApproved_FiltersDurationAndDifficulty()
    {
        var author = AddUser();
        var quick = AddRecipe(author, Status.Approved, "Rápida", 10);
        AddRecipe(author, Status.Approved, "Demorada", 60);
        AddRecipe(author, Status.Pending, "Pendente", 5);
        _context.ChangeTracker.Clear();
        // Os filtros de texto usam collation de SQL Server; não os simulamos aqui.
        Assert.Equal(quick.Id, Assert.Single(_recipes.SearchApproved(null, null, null, Difficulty.Easy, 20)).Id);
    }

    [Fact]
    public void RecipeRepository_GetByAuthorId_ReturnsOwnRecipeAndLatestRevision()
    {
        var author = AddUser();
        var other = AddUser("other@example.test");
        var recipe = AddRecipe(author, Status.Approved);
        AddRecipe(other, Status.Approved);
        var first = new RecipeRevision { RecipeId = recipe.Id, Title = "Primeira", Status = Status.Rejected };
        _context.RecipeRevisions.Add(first);
        _unit.SaveChanges();
        var latest = new RecipeRevision { RecipeId = recipe.Id, Title = "Última", Status = Status.Pending };
        _context.RecipeRevisions.Add(latest);
        _unit.SaveChanges();
        _context.ChangeTracker.Clear();
        var result = Assert.Single(_recipes.GetByAuthorId(author.Id));
        Assert.Equal(recipe.Id, result.Id);
        Assert.Equal(latest.Id, Assert.Single(result.Revisions).Id);
        Assert.Null(_recipes.GetByAuthorIdWithDetails(recipe.Id, other.Id));
        Assert.True(_recipes.HasPendingRevision(recipe.Id));
        Assert.Equal(latest.Id, Assert.Single(new RecipeRevisionRepository(_context).GetPending()).Id);
    }

    [Fact]
    public void RecipeRepository_Delete_RemovesDependentRowsButPreservesCatalog()
    {
        var author = AddUser();
        var visitor = AddUser("visitor@example.test");
        var recipe = AddRecipe(author, Status.Approved);
        var otherRecipe = AddRecipe(author, Status.Approved, "Outra receita");
        var ingredient = new Ingredient { Title = "Ovos", IsValidated = true };
        var category = new Category { Title = "Sobremesas" };
        _context.Ingredients.Add(ingredient);
        _context.Categories.Add(category);
        recipe.Categories.Add(category);
        otherRecipe.Categories.Add(category);
        _unit.SaveChanges();
        _context.RecipeIngredients.Add(new RecipeIngredient { RecipeId = recipe.Id, IngredientId = ingredient.Id, Quantity = 2 });
        _context.RecipeIngredients.Add(new RecipeIngredient { RecipeId = otherRecipe.Id, IngredientId = ingredient.Id, Quantity = 1 });
        _context.Steps.Add(new Step { RecipeId = recipe.Id, Title = "Preparar", Description = "Misturar", Order = 1 });
        _context.Comments.Add(new Comment { RecipeId = recipe.Id, UserId = visitor.Id, Text = "Gostei" });
        _context.Ratings.Add(new Rating { RecipeId = recipe.Id, UserId = visitor.Id, Value = 5 });
        _context.Favorites.Add(new Favorite { RecipeId = recipe.Id, UserId = visitor.Id });
        var revision = new RecipeRevision { RecipeId = recipe.Id, Title = "Revisão", Status = Status.Pending };
        _context.RecipeRevisions.Add(revision);
        _unit.SaveChanges();
        _context.RecipeRevisionIngredients.Add(new RecipeRevisionIngredient { RecipeRevisionId = revision.Id, IngredientId = ingredient.Id, Quantity = 3 });
        _context.RecipeRevisionCategories.Add(new RecipeRevisionCategory { RecipeRevisionId = revision.Id, CategoryId = category.Id });
        _context.RecipeRevisionSteps.Add(new RecipeRevisionStep { RecipeRevisionId = revision.Id, Title = "Preparar", Description = "Misturar", Order = 1 });
        _unit.SaveChanges();
        _context.ChangeTracker.Clear();

        Assert.NotNull(_recipes.Delete(recipe.Id));
        _unit.SaveChanges();
        _context.ChangeTracker.Clear();

        Assert.Null(_recipes.GetById(recipe.Id));
        Assert.NotNull(_recipes.GetById(otherRecipe.Id));
        Assert.Empty(_context.Comments);
        Assert.Empty(_context.Ratings);
        Assert.Empty(_context.Favorites);
        Assert.Empty(_context.Steps);
        Assert.Empty(_context.RecipeRevisions);
        Assert.Empty(_context.RecipeRevisionIngredients);
        Assert.Empty(_context.RecipeRevisionCategories);
        Assert.Empty(_context.RecipeRevisionSteps);
        Assert.Equal(otherRecipe.Id, Assert.Single(_context.RecipeIngredients).RecipeId);
        Assert.Single(_context.Ingredients);
        Assert.Single(_context.Categories);
        Assert.Equal(2, _context.Users.Count());
        Assert.Single(_recipes.GetApprovedByIdWithDetails(otherRecipe.Id)!.Categories);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Database_DuplicateRatingOrFavorite_IsRejected(bool rating)
    {
        var author = AddUser();
        var visitor = AddUser("visitor@example.test");
        var recipe = AddRecipe(author, Status.Approved);
        if (rating)
        {
            _context.Ratings.Add(new Rating { RecipeId = recipe.Id, UserId = visitor.Id, Value = 4 });
            _unit.SaveChanges();
            _context.Ratings.Add(new Rating { RecipeId = recipe.Id, UserId = visitor.Id, Value = 5 });
        }
        else
        {
            _context.Favorites.Add(new Favorite { RecipeId = recipe.Id, UserId = visitor.Id });
            _unit.SaveChanges();
            _context.Favorites.Add(new Favorite { RecipeId = recipe.Id, UserId = visitor.Id });
        }
        Assert.Throws<DbUpdateException>(() => _unit.SaveChanges());
    }

    public void Dispose()
    {
        _context.Dispose();
        _connection.Dispose();
    }
}
