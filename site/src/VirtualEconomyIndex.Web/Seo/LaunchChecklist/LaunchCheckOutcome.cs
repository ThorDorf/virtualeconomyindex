namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist;

public enum LaunchCheckOutcome
{
    Pass,

    Fail,

    /// <summary>A person has to look: the program cannot decide it from where it runs.</summary>
    Manual,
}
