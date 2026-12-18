using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Validation;

namespace VirtualEconomyIndex.Data.Configurations.Validation;

/// <summary>
/// Table <c>validation_sign_ups</c> (data model section 2.7): one row per address and demand test. No foreign keys;
/// the retention service deletes a row after <c>delete_after_utc</c>.
/// </summary>
internal sealed class ValidationSignUpConfiguration : IEntityTypeConfiguration<ValidationSignUp>
{
    public void Configure(EntityTypeBuilder<ValidationSignUp> builder)
    {
        builder.ToTable("validation_sign_ups");
        builder.HasKey(signUp => signUp.Identifier);

        builder.Property(signUp => signUp.ExperimentKey).HasMaxLength(40).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(signUp => signUp.ArmKey).HasMaxLength(40).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(signUp => signUp.NormalizedEmail).HasMaxLength(256).IsRequired();
        builder.Property(signUp => signUp.ChoiceKeys).HasMaxLength(200);
        builder.Property(signUp => signUp.PageType).HasMaxLength(32).IsRequired();
        builder.Property(signUp => signUp.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(signUp => signUp.NotifiedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(signUp => signUp.DeleteAfterUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(signUp => new { signUp.ExperimentKey, signUp.NormalizedEmail })
            .IsUnique()
            .HasDatabaseName("uq_validation_sign_ups_experiment_key_normalized_email");
        builder.HasIndex(signUp => signUp.DeleteAfterUtc).HasDatabaseName("ix_validation_sign_ups_delete_after_utc");
    }
}
