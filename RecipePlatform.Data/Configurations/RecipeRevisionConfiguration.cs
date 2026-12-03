using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecipePlatform.Domain.Entities;

namespace RecipePlatform.Data.Configurations;

public class RecipeRevisionConfiguration : IEntityTypeConfiguration<RecipeRevision>
{
    public void Configure(EntityTypeBuilder<RecipeRevision> builder)
    {
        // Relação entre RecipeRevision e Recipe

        // A imagem é opcional e tem um limite de tamanho.
        builder.Property(revision => revision.ImageUrl).HasMaxLength(2048);

        builder.HasOne(revision => revision.Recipe)
            .WithMany(recipe => recipe.Revisions)
            .HasForeignKey(revision => revision.RecipeId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
