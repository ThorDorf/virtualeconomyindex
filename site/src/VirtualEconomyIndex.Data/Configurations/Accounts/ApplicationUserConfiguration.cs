using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>users</c> (data model section 2.5): the ASP.NET Core Identity user with <see cref="long"/> keys. The context
/// is not an <c>IdentityDbContext</c>, so this configuration declares what <c>IdentityUserContext.OnModelCreating</c>
/// would, under the names of the data model.
/// </summary>
internal sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    /// <summary>Length of the Identity name, email and telephone columns.</summary>
    public const int IdentityTextLength = 256;

    /// <summary>Length of the security and concurrency stamps (data model section 2.5).</summary>
    public const int StampLength = 64;

    private static readonly ValueConverter<DateTimeOffset, DateTime> UtcDateTimeConverter = new(
        value => value.UtcDateTime,
        value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)));

    /// <remarks>
    /// The quiet-hours columns are converted to <see cref="TimeSpan"/> because Oracle's <c>MySql.EntityFrameworkCore</c>
    /// 10.0.12 reads a <c>time</c> column as <see cref="TimeSpan"/> and fails to cast it to <see cref="TimeOnly"/>.
    /// </remarks>
    private static readonly ValueConverter<TimeOnly, TimeSpan> TimeOfDayConverter = new(
        value => value.ToTimeSpan(),
        value => TimeOnly.FromTimeSpan(value));

    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.Id);

        builder.Property(user => user.Id).HasColumnName("identifier");
        builder.Property(user => user.UserName).HasMaxLength(IdentityTextLength);
        builder.Property(user => user.NormalizedUserName).HasMaxLength(IdentityTextLength);
        builder.Property(user => user.Email).HasMaxLength(IdentityTextLength);
        builder.Property(user => user.NormalizedEmail).HasMaxLength(IdentityTextLength);
        builder.Property(user => user.EmailConfirmed).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(user => user.SecurityStamp).HasMaxLength(StampLength);
        builder.Property(user => user.ConcurrencyStamp).HasMaxLength(StampLength).IsConcurrencyToken();
        builder.Property(user => user.PhoneNumber).HasMaxLength(IdentityTextLength);
        builder.Property(user => user.PhoneNumberConfirmed).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(user => user.TwoFactorEnabled).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(user => user.LockoutEnd)
            .HasColumnName("lockout_end_utc")
            .HasColumnType(CatalogueColumnTypes.DateTime)
            .HasConversion(UtcDateTimeConverter);
        builder.Property(user => user.LockoutEnabled).HasColumnType(CatalogueColumnTypes.Boolean);

        builder.Property(user => user.DisplayName).HasMaxLength(60).IsRequired();
        builder.Property(user => user.PreferredCurrencyCode).HasMaxLength(10).IsRequired();
        builder.Property(user => user.LastSignedInAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(user => user.MarketingConsentAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(user => user.TimeZoneName).HasMaxLength(64);
        builder.Property(user => user.QuietHoursStartLocal).HasColumnType(AccountColumnTypes.Time).HasConversion(TimeOfDayConverter);
        builder.Property(user => user.QuietHoursEndLocal).HasColumnType(AccountColumnTypes.Time).HasConversion(TimeOfDayConverter);
        builder.Property(user => user.InactivityWarningSentAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(user => user.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(user => user.NormalizedUserName).IsUnique().HasDatabaseName("uq_users_normalized_user_name");
        builder.HasIndex(user => user.NormalizedEmail).HasDatabaseName("ix_users_normalized_email");

        builder.HasMany<IdentityUserClaim<long>>()
            .WithOne()
            .HasForeignKey(claim => claim.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_user_claims_user_identifier");
        builder.HasMany<ApplicationUserLogin>()
            .WithOne()
            .HasForeignKey(login => login.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_user_external_logins_user_identifier");
        builder.HasMany<IdentityUserToken<long>>()
            .WithOne()
            .HasForeignKey(token => token.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_user_tokens_user_identifier");
        builder.HasMany<IdentityUserRole<long>>()
            .WithOne()
            .HasForeignKey(userRole => userRole.UserId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_user_roles_user_identifier");
    }
}
