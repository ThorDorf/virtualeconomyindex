# Placeholder home page

`GET /` answers a small static HTML document (title and message from configuration, `noindex`, no script, no cookie)
until workstream WEB adds the real home page. The route has order 1000, so a Razor page at `/` wins without any edit here.

## The pattern every feature copies

| File | Purpose |
|---|---|
| `PlaceholderHomePageOptions.cs` | The configuration section, validated with data annotations at start |
| `PlaceholderHomePageServiceCollectionExtensions.cs` | `AddPlaceholderHomePage(services, configuration)`: everything the feature registers |
| `PlaceholderHomePageModule.cs` | `IFeatureModule` that calls the method above; `IEndpointModule` that maps the feature's routes |
| `../../Configuration/Web.PlaceholderHomePage.json` | The defaults of the section (a configuration fragment) |

The host finds the module by assembly scanning (architecture section 2.3), loads the fragment before `appsettings*.json`
and environment variables, and calls `Register` and `MapEndpoints`. Never edit `Program.cs`, `appsettings*.json` or a
shared list to add a feature.

## Configuration

| Key | Default |
|---|---|
| `PlaceholderHomePage:Enabled` | `true`; `false` leaves `/` unmapped by this feature |
| `PlaceholderHomePage:Title` | `Virtual Economy Index` |
| `PlaceholderHomePage:Message` | One sentence saying the site is being built |
