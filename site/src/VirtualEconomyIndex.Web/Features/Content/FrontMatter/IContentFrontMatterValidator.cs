namespace VirtualEconomyIndex.Web.Features.Content.FrontMatter;

/// <summary>Checks every rule of specification section 9.1 for one parsed content file.</summary>
public interface IContentFrontMatterValidator
{
    /// <summary>One error per broken rule; an empty list means the file is valid.</summary>
    IReadOnlyList<ContentValidationError> Validate(ContentFile file);
}
