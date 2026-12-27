namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>What gave a program away that poses as a browser.</summary>
public enum ProgramReason
{
    /// <summary>It says that it is a program.</summary>
    NamesItself,

    /// <summary>It does not say which languages its user reads.</summary>
    NoLanguage,

    /// <summary>It says that it is Chrome on a computer, without the brand that Chrome always sends.</summary>
    NoBrand,

    /// <summary>It sends a brand that the browser it claims to be does not have, such as an iPhone that says Chrome.</summary>
    WrongBrand,
}
