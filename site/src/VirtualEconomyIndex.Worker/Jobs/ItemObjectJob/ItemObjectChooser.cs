using System.Security.Cryptography;
using System.Text;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Worker.Jobs.ItemObjectJob;

/// <summary>Chooses the drawing and its colour for one item. The same name always gives the same drawing.</summary>
public sealed class ItemObjectChooser
{
    private const string Of = "of";

    private readonly ItemObjectJobOptions options;
    private readonly Dictionary<string, string> objectByWord;
    private readonly Dictionary<string, string> colourByWord;
    private readonly Dictionary<ItemObjectGame, Dictionary<string, string>> objectByWordOfGame = [];

    public ItemObjectChooser(ItemObjectJobOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options;
        objectByWord = Invert(options.ObjectWords);
        colourByWord = Invert(options.ColourWords);
    }

    /// <summary>The value for <c>items.image_source_url</c>, for example <c>object:potion-red</c>.</summary>
    public string Choose(ItemObjectGame game, string? categorySlug, string itemName)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(itemName);

        var words = Words(itemName);
        var drawing = (categorySlug is null ? null : game.CategoryObjects.GetValueOrDefault(categorySlug))
            ?? Find(ObjectByWord(game), NounsFirst(words))
            ?? (categorySlug is null ? null : game.CategoryUsualObjects.GetValueOrDefault(categorySlug))
            ?? game.UsualObject;
        var colour = Find(colourByWord, words)
            ?? options.UsualColours.GetValueOrDefault(drawing)
            ?? options.Colours[SHA256.HashData(Encoding.UTF8.GetBytes(itemName))[0] % options.Colours.Length];
        if (options.UsualColours.GetValueOrDefault(drawing) != colour && options.ColourSubstitutes.TryGetValue(colour, out var substitute))
        {
            colour = substitute;
        }

        return ItemDrawing.KeyOf(drawing, colour);
    }

    /// <summary>The words of every game, with those of <paramref name="game"/> in place of the same words.</summary>
    private Dictionary<string, string> ObjectByWord(ItemObjectGame game)
    {
        if (game.ObjectWords.Count == 0)
        {
            return objectByWord;
        }

        if (!objectByWordOfGame.TryGetValue(game, out var words))
        {
            words = new Dictionary<string, string>(objectByWord, StringComparer.Ordinal);
            foreach (var (word, drawing) in Invert(game.ObjectWords))
            {
                words[word] = drawing;
            }

            objectByWordOfGame.Add(game, words);
        }

        return words;
    }

    /// <summary>What a thing is stands last ("Adamant med helm"), or last before "of" ("Essence of Hatred").</summary>
    private static IEnumerable<string> NounsFirst(List<string> words)
    {
        var end = words.IndexOf(Of);
        return end <= 0 ? words.AsEnumerable().Reverse() : words.Take(end).Reverse().Concat(words.Skip(end + 1).Reverse());
    }

    private static string? Find(Dictionary<string, string> meanings, IEnumerable<string> words) => words
        .Select(word => meanings.GetValueOrDefault(word) ?? (word.EndsWith('s') ? meanings.GetValueOrDefault(word[..^1]) : null))
        .FirstOrDefault(meaning => meaning is not null);

    private static List<string> Words(string name)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        foreach (var character in name)
        {
            if (char.IsLetter(character))
            {
                word.Append(char.ToLowerInvariant(character));
            }
            else if (character != '\'' && word.Length > 0)
            {
                words.Add(word.ToString());
                word.Clear();
            }
        }

        if (word.Length > 0)
        {
            words.Add(word.ToString());
        }

        return words;
    }

    private static Dictionary<string, string> Invert(Dictionary<string, string[]> wordsByMeaning)
    {
        var meaningByWord = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (meaning, words) in wordsByMeaning)
        {
            foreach (var word in words)
            {
                meaningByWord[word] = meaning;
            }
        }

        return meaningByWord;
    }
}
