using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RecipePlatform.Data.Migrations
{
    public partial class ValidateExistingIngredients : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Validar os ingredientes associados a receitas aprovadas
            migrationBuilder.Sql(@"
                UPDATE [Ingredients]
                SET [IsValidated] = 1
                WHERE [IsValidated] = 0
                AND [Id] IN (
                    SELECT ri.[IngredientId]
                    FROM [RecipeIngredients] ri
                    INNER JOIN [Recipes] r
                        ON r.[Id] = ri.[RecipeId]
                    WHERE r.[Status] = 2
                );
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Não reverter a validação para evitar alterar
            // ingredientes entretanto validados pelo administrador.
        }
    }
}