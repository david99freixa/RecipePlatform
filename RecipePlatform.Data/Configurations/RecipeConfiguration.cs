using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecipePlatform.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace RecipePlatform.Data.Configurations;

public class RecipeConfiguration : IEntityTypeConfiguration<Recipe>
{
    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        // A imagem é opcional e tem um limite de tamanho.
        builder.Property(recipe => recipe.ImageUrl).HasMaxLength(2048);

        builder.HasOne(recipe => recipe.Author)
            .WithMany(user => user.Recipes)
            .HasForeignKey(recipe => recipe.AuthorId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
