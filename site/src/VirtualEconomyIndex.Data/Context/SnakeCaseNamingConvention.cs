using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>
/// Gives every table and column a <c>snake_case</c> name (data model section 0) when the model is finalised.
/// Names set explicitly (<c>ToTable</c>, <c>HasColumnName</c> or the matching attributes) win, because the names are
/// set with convention precedence, which explicit and data-annotation configuration overrides.
/// </summary>
public sealed class SnakeCaseNamingConvention : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(IConventionModelBuilder modelBuilder, IConventionContext<IConventionModelBuilder> context)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            if (entityType.IsMappedToJson())
            {
                continue;
            }

            var tableName = entityType.GetTableName();
            if (tableName is not null)
            {
                entityType.Builder.ToTable(SnakeCaseNamer.ToSnakeCase(tableName), entityType.GetSchema());
            }

            foreach (var property in entityType.GetDeclaredProperties())
            {
                var columnName = property.GetColumnName();
                if (!string.IsNullOrEmpty(columnName))
                {
                    property.Builder.HasColumnName(SnakeCaseNamer.ToSnakeCase(columnName));
                }
            }
        }
    }
}
