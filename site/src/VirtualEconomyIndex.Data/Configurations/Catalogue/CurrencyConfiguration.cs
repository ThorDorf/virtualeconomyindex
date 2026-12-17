using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>
/// Table <c>currencies</c> (data model section 2.2) and its 31 fiat seed rows (section 5; DAT-010 step 2): the seven
/// selectable currencies first, then the other European Central Bank currencies. Names are the ISO 4217 English names.
/// </summary>
internal sealed class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> builder)
    {
        builder.ToTable("currencies");
        builder.HasKey(currency => currency.Identifier);

        builder.Property(currency => currency.Code).HasMaxLength(10).IsRequired();
        builder.Property(currency => currency.Name).HasMaxLength(100).IsRequired();
        builder.Property(currency => currency.Symbol).HasMaxLength(8).IsRequired();
        builder.Property(currency => currency.CurrencyType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(currency => currency.DecimalPlaces).HasColumnType("tinyint");
        builder.Property(currency => currency.IsSelectable).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(currency => currency.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(currency => currency.Code).IsUnique().HasDatabaseName("uq_currencies_code");
        builder.HasIndex(currency => currency.GameIdentifier).HasDatabaseName("ix_currencies_game_identifier");

        builder.HasOne<Game>()
            .WithMany()
            .HasForeignKey(currency => currency.GameIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_currencies_game_identifier");

        builder.HasData(
            Seed(1, "USD", "US Dollar", "$", 2, isSelectable: true),
            Seed(2, "EUR", "Euro", "€", 2, isSelectable: true),
            Seed(3, "GBP", "Pound Sterling", "£", 2, isSelectable: true),
            Seed(4, "DKK", "Danish Krone", "kr", 2, isSelectable: true),
            Seed(5, "PLN", "Zloty", "zł", 2, isSelectable: true),
            Seed(6, "BRL", "Brazilian Real", "R$", 2, isSelectable: true),
            Seed(7, "TRY", "Turkish Lira", "₺", 2, isSelectable: true),
            Seed(8, "JPY", "Yen", "¥", 0, isSelectable: false),
            Seed(9, "CZK", "Czech Koruna", "Kč", 2, isSelectable: false),
            Seed(10, "HUF", "Forint", "Ft", 0, isSelectable: false),
            Seed(11, "RON", "Romanian Leu", "lei", 2, isSelectable: false),
            Seed(12, "SEK", "Swedish Krona", "kr", 2, isSelectable: false),
            Seed(13, "CHF", "Swiss Franc", "CHF", 2, isSelectable: false),
            Seed(14, "ISK", "Iceland Krona", "kr", 0, isSelectable: false),
            Seed(15, "NOK", "Norwegian Krone", "kr", 2, isSelectable: false),
            Seed(16, "AUD", "Australian Dollar", "A$", 2, isSelectable: false),
            Seed(17, "CAD", "Canadian Dollar", "CA$", 2, isSelectable: false),
            Seed(18, "CNY", "Yuan Renminbi", "¥", 2, isSelectable: false),
            Seed(19, "HKD", "Hong Kong Dollar", "HK$", 2, isSelectable: false),
            Seed(20, "IDR", "Rupiah", "Rp", 0, isSelectable: false),
            Seed(21, "ILS", "New Israeli Sheqel", "₪", 2, isSelectable: false),
            Seed(22, "INR", "Indian Rupee", "₹", 2, isSelectable: false),
            Seed(23, "KRW", "Won", "₩", 0, isSelectable: false),
            Seed(24, "MXN", "Mexican Peso", "MX$", 2, isSelectable: false),
            Seed(25, "MYR", "Malaysian Ringgit", "RM", 2, isSelectable: false),
            Seed(26, "NZD", "New Zealand Dollar", "NZ$", 2, isSelectable: false),
            Seed(27, "PHP", "Philippine Peso", "₱", 2, isSelectable: false),
            Seed(28, "SGD", "Singapore Dollar", "S$", 2, isSelectable: false),
            Seed(29, "THB", "Baht", "฿", 2, isSelectable: false),
            Seed(30, "ZAR", "Rand", "R", 2, isSelectable: false));
    }

    private static Currency Seed(short identifier, string code, string name, string symbol, byte decimalPlaces, bool isSelectable)
    {
        return new Currency
        {
            Identifier = identifier,
            Code = code,
            Name = name,
            Symbol = symbol,
            CurrencyType = CurrencyType.Fiat,
            DecimalPlaces = decimalPlaces,
            GameIdentifier = null,
            IsSelectable = isSelectable,
            SortOrder = identifier,
            CreatedAtUtc = CatalogueColumnTypes.SeedCreatedAtUtc,
        };
    }
}
