using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The tools of a game as cards that carry the current answer of every tool that has one. A tool without a real picture shows the best known item of its game.</summary>
public sealed class AnsweredToolCards(ToolCards cards, IEnumerable<IToolHighlight> highlights, IItemPictureColour pictureColour, GameFaces gameFaces)
{
    public async Task<IReadOnlyList<ToolCard>> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var plain = await cards.GetAsync(gameSlug, exceptToolSlug: null, cancellationToken);
        var answers = new Dictionary<string, ToolHighlight>(StringComparer.Ordinal);
        foreach (var highlight in highlights)
        {
            var path = $"/{gameSlug}/tools/{highlight.ToolSlug}/";
            if (plain.Any(card => card.Url == path) && await highlight.GetAsync(gameSlug, cancellationToken) is { } answer)
            {
                answers[path] = answer;
            }
        }

        var face = (await gameFaces.GetAsync(cancellationToken)).GetValueOrDefault(gameSlug)?.ImageKey;
        return [.. plain.Select(card =>
        {
            var answer = answers.GetValueOrDefault(card.Url);
            var picture = ItemDrawing.RealPicture(answer?.ImageKey ?? card.ImageKey) ?? face;
            return card with { Highlight = answer, ImageKey = picture, Tint = pictureColour.GetHueStep(picture, gameSlug) ?? card.Tint };
        })];
    }
}
