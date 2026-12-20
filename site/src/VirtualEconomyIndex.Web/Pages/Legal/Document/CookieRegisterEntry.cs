namespace VirtualEconomyIndex.Web.Pages.Legal.Document;

/// <summary>One row of the cookie register (<c>content/legal/cookie-register.json</c>).</summary>
public sealed record CookieRegisterEntry(string Name, string Purpose, string Duration, string Provider, string Category);
