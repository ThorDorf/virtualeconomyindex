namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// One part of the sample data set. Every implementation in the Data assembly is found and registered by
/// <see cref="SampleDataServiceCollectionExtensions.AddSampleData"/>; the seeder runs the parts in <see cref="Order"/>
/// (catalogue 100, prices 200, pages and accounts 300 and above).
/// </summary>
public interface ISampleDataPart
{
    /// <summary>The position of this part; lower numbers run first.</summary>
    int Order { get; }

    /// <summary>Writes the rows of this part. Each part is responsible for its own transaction.</summary>
    Task SeedAsync(SampleDataContext context, CancellationToken cancellationToken);
}
