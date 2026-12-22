using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>item_classes</c> (data model section 2.1) and the twelve Counter-Strike 2 classes (section 5), plus the one class of the Magic pilot (EXP-044).</summary>
internal sealed class ItemClassConfiguration : IEntityTypeConfiguration<ItemClass>
{
    private const short CounterStrike2GameIdentifier = 1;

    private const short MagicTheGatheringGameIdentifier = 2;

    public void Configure(EntityTypeBuilder<ItemClass> builder)
    {
        builder.ToTable("item_classes");
        builder.HasKey(itemClass => itemClass.Identifier);

        builder.Property(itemClass => itemClass.ClassKey).HasMaxLength(32).IsRequired();
        builder.Property(itemClass => itemClass.Name).HasMaxLength(100).IsRequired();
        builder.Property(itemClass => itemClass.PluralName).HasMaxLength(100).IsRequired();
        builder.Property(itemClass => itemClass.TemplateName).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(itemClass => itemClass.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(itemClass => new { itemClass.GameIdentifier, itemClass.ClassKey })
            .IsUnique()
            .HasDatabaseName("uq_item_classes_game_identifier_class_key");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(itemClass => itemClass.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_item_classes_game_identifier");

        builder.HasData(
            Seed(1, "WeaponSkin", "Weapon skin", "Weapon skins", ItemClassTemplate.Item),
            Seed(2, "Knife", "Knife", "Knives", ItemClassTemplate.Item),
            Seed(3, "Gloves", "Gloves", "Gloves", ItemClassTemplate.Item),
            Seed(4, "Sticker", "Sticker", "Stickers", ItemClassTemplate.Item),
            Seed(5, "Agent", "Agent", "Agents", ItemClassTemplate.Item),
            Seed(6, "Charm", "Charm", "Charms", ItemClassTemplate.Item),
            Seed(7, "Container", "Container", "Containers", ItemClassTemplate.Container),
            Seed(8, "Key", "Key", "Keys", ItemClassTemplate.Item),
            Seed(9, "Patch", "Patch", "Patches", ItemClassTemplate.Item),
            Seed(10, "MusicKit", "Music kit", "Music kits", ItemClassTemplate.Item),
            Seed(11, "Graffiti", "Graffiti", "Graffiti", ItemClassTemplate.Item),
            Seed(12, "Other", "Other item", "Other items", ItemClassTemplate.Item),
            Seed(13, "Card", "Card", "Cards", ItemClassTemplate.Item, MagicTheGatheringGameIdentifier));
    }

    private static ItemClass Seed(short identifier, string classKey, string name, string pluralName, ItemClassTemplate templateName, short gameIdentifier = CounterStrike2GameIdentifier)
    {
        return new ItemClass
        {
            Identifier = identifier,
            GameIdentifier = gameIdentifier,
            ClassKey = classKey,
            Name = name,
            PluralName = pluralName,
            TemplateName = templateName,
            SortOrder = identifier,
            CreatedAtUtc = CatalogueColumnTypes.SeedCreatedAtUtc,
        };
    }
}
