using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>game_update_entities</c> (data model section 2.4): what a game update released.</summary>
internal sealed class GameUpdateEntityConfiguration : IEntityTypeConfiguration<GameUpdateEntity>
{
    public void Configure(EntityTypeBuilder<GameUpdateEntity> builder)
    {
        builder.ToTable("game_update_entities");
        builder.HasKey(entity => new { entity.GameUpdateIdentifier, entity.EntityType, entity.EntityIdentifier });

        builder.Property(entity => entity.GameUpdateIdentifier).ValueGeneratedNever();
        builder.Property(entity => entity.EntityType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).ValueGeneratedNever();
        builder.Property(entity => entity.EntityIdentifier).ValueGeneratedNever();
        builder.Property(entity => entity.FirstObservedPrice).HasPrecision(18, 4);
        builder.Property(entity => entity.FirstObservedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(entity => new { entity.EntityType, entity.EntityIdentifier })
            .HasDatabaseName("ix_game_update_entities_entity_type_entity_identifier");

        builder.HasOne<GameUpdate>()
            .WithMany(update => update.Entities)
            .HasForeignKey(entity => entity.GameUpdateIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_game_update_entities_game_update_identifier");
    }
}
