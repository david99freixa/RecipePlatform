using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecipePlatform.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddIngredientValidation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsValidated",
                table: "Ingredients",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Validar os ingredientes das receitas já aprovadas
            migrationBuilder.Sql(@"
        UPDATE [Ingredients]
        SET [IsValidated] = 1
        WHERE [Id] IN (
            SELECT ri.[IngredientId]
            FROM [RecipeIngredients] ri
            INNER JOIN [Recipes] r
                ON r.[Id] = ri.[RecipeId]
            WHERE r.[Status] = 2
        );
            ");
        }
        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsValidated",
                table: "Ingredients");
        }
    }
}
