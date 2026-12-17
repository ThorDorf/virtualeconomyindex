using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Domain.Tests.Site;

public sealed class ScopeKeysTests
{
    [Fact]
    public void Item_collection_and_update_scopes_use_the_game_identifier()
    {
        Assert.Equal("game:1:item", ScopeKeys.ForItems(1));
        Assert.Equal("game:1:collection", ScopeKeys.ForCollections(1));
        Assert.Equal("game:12:update", ScopeKeys.ForUpdates(12));
    }

    [Fact]
    public void Variant_scope_uses_the_item_identifier()
    {
        Assert.Equal("item:5321:variant", ScopeKeys.ForVariants(5321));
    }

    [Fact]
    public void Category_scope_uses_the_parent_or_root()
    {
        Assert.Equal("game:1:category:root", ScopeKeys.ForCategories(1, null));
        Assert.Equal("game:1:category:44", ScopeKeys.ForCategories(1, 44));
    }

    [Fact]
    public void Global_scopes_are_constants()
    {
        Assert.Equal("global:marketplace", ScopeKeys.Marketplaces);
        Assert.Equal("global:index", ScopeKeys.Indexes);
        Assert.Equal("global:content", ScopeKeys.Content);
    }
}
