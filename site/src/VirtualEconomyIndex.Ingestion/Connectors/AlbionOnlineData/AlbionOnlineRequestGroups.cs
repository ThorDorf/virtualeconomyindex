namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>Splits item identifiers into groups that fit into one address.</summary>
internal static class AlbionOnlineRequestGroups
{
    /// <summary>The identifiers of each group, joined with commas and escaped, at most <paramref name="maximumCharacters"/> long.</summary>
    public static IReadOnlyList<string> Create(IEnumerable<string> identifiers, int maximumCharacters)
    {
        List<string> groups = [];
        List<string> group = [];
        int length = 0;
        foreach (string identifier in identifiers.Select(Uri.EscapeDataString))
        {
            if (group.Count > 0 && length + identifier.Length + 1 > maximumCharacters)
            {
                groups.Add(string.Join(',', group));
                group.Clear();
                length = 0;
            }

            group.Add(identifier);
            length += identifier.Length + 1;
        }

        if (group.Count > 0)
        {
            groups.Add(string.Join(',', group));
        }

        return groups;
    }
}
