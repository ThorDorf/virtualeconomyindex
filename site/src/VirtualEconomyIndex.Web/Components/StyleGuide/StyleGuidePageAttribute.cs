using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>Applies <see cref="StyleGuidePageFilter"/> to a style guide page model.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class StyleGuidePageAttribute : TypeFilterAttribute
{
    public StyleGuidePageAttribute()
        : base(typeof(StyleGuidePageFilter))
    {
    }
}
