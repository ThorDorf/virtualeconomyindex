# FND: Foundation

## Purpose

This workstream builds the smallest skeleton that lets the site go live in week 1 and lets other workstreams work in parallel (decision section 0, MIN-1 to MIN-3). It creates the solution with every project of decisions section 4, the self-registration contracts (REPO-3), the database context and migrator, the one deployable application `VirtualEconomyIndex.Web`, the background job runner that runs inside it (TECH-4), the pull request workflow and `CLAUDE.md` commands.

There is **one host**. `VirtualEconomyIndex.Web` is the only project with a `Program.cs`. It serves pages, maps the `/api/` endpoints of the class library `VirtualEconomyIndex.Api` (they are ordinary `IEndpointModule` classes, found by discovery), and runs the jobs of the class library `VirtualEconomyIndex.Worker` as hosted services when `Jobs:Enabled` is true. Migrations run at application start.

**Fast path to the live site.** FND-001, FND-005, FND-009 and FND-012 are a strict chain; after FND-012 the site can be packaged and deployed by workstream OPS (OPS-001 and OPS-022 give `milestone:production-live`). FND-023 (pull request workflow) starts right after FND-001 and runs beside the chain. FND-006, FND-014, FND-016, FND-018 and FND-020 run after FND-012, in parallel where their dependencies allow. FND-025 checks everything and provides `milestone:skeleton`. FND-026 waits for a table of workstream DAT.

Task numbers are kept from the first version of this file, so they have gaps; follow the `Depends on` fields, not the numbers.

## Owned paths

- `.github/` except `.github/workflows/deploy.yml` (workstream OPS)
- `CLAUDE.md` (the "Commands" section only), `.gitignore`, `.gitattributes`, `content/.gitkeep`, `extension/.gitkeep`, `docs/tasks/done/.gitkeep`
- Build configuration: `site/global.json`, `site/nuget.config`, `site/.editorconfig`, `site/Directory.Build.props`, `site/Directory.Build.targets`, `site/Directory.Packages.props`, `site/VirtualEconomyIndex.slnx`, `site/README.md`, every project file at the moment it is created
- The folders and files named in each task below
- Local development only: `infrastructure/compose.development.yaml`, `infrastructure/development.env.example`, `infrastructure/mysql/development/`

After `milestone:skeleton`, a project file, `Directory.Packages.props` and `site/Directory.Build.targets` may be edited by a task of another workstream that lists the file in its owned paths and, for `Directory.Packages.props`, holds the `packages` lock.

## Conventions for every FND task

1. **Names.** One public type per file, file name equals type name. No abbreviated identifiers (TECH-14). Namespace equals project name plus folder path.
2. **Commands before every pull request:** `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`.
3. **Tests.** xUnit 2.9 line. Unit tests need no database and no network. Tests that start a container carry `[Trait("Category", "Integration")]`; Playwright tests carry `[Trait("Category", "EndToEnd")]`. Time comes from `TimeProvider`; tests use `FakeTimeProvider`.
4. **Configuration.** Options classes are bound with `ValidateDataAnnotations().ValidateOnStart()`. Feature keys live in a fragment `Configuration/<ProjectShortName>.<FeatureName>.json` (short names `Data`, `Ingestion`, `Notifications`, `Worker`, `Web`, `Api`). Only FND-012 writes `appsettings*.json`.
5. **Package versions.** "Newest stable" means the newest stable nuget.org version that supports `net10.0`; record it in the completion note. Never a preview.
6. **Verify items** are checked on the primary source and recorded under "Verified facts" in `docs/tasks/done/<TASK-ID>.md`.
7. **Stop rule.** If a step cannot be done as written, change nothing outside the owned paths and report under "Follow-up needed". Do not redesign.

## Choices made where the specification is silent or disagrees

| Topic | Choice used in this file |
|---|---|
| Project references | Web references Domain, Data, Worker and Api, so discovery finds the job and endpoint modules. Worker references Domain, Data, Ingestion, Notifications. Api references Domain, Data. `Worker.Tests` and `Api.Tests` may also reference Web, to use `WebApplicationFactory<Program>` |
| Named MySQL locks | Lock names start with the database name (`<database>:migrations`, `<database>:job:<Name>`), because the simply.com MySQL server is shared with other databases and named locks are server-wide |
| Health | One public route `GET /health` (database reachable and no pending migration), used by the deploy script and the container health check (HOST-7) |
| Logging | The built-in JSON console formatter in every environment except `Development` (HOST-7: logs to standard output). No Sentry, no OpenTelemetry exporter (MIN-6) |
| Placeholder home page | A sample feature maps `GET /` with a low route priority, so the first real home page of workstream WEB replaces it without editing it (FND-012) |
| Job schedule extras | `DaysOfWeek`, `DayOfMonth` and `RunAtStartup` are kept because workstream ING relies on them |

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| FND-001 | Repository files, build configuration, solution and architecture test | 0 | none |
| FND-005 | Module discovery and Web composition contracts | 0 | `contract:IFeatureModule`, `contract:IEndpointModule`, `contract:ModuleDiscovery`, `contract:ISitemapSectionProvider`, `contract:INavigationEntryProvider` |
| FND-006 | Background job contracts and schedule reader | 0 | `contract:IBackgroundJob`, `contract:IBackgroundJobSource`, `contract:AddBackgroundJob` |
| FND-009 | Database context, migrator, host commands and local database | 0 | `contract:VirtualEconomyIndexDbContext`, `contract:DatabaseMigrator`, `contract:IPostMigrationStep`, `contract:IHostCommand` |
| FND-012 | Web host, health, logging and placeholder home page | 0 | `contract:HealthEndpoints` |
| FND-014 | Security headers and rate limiting | 0 | `contract:RateLimitingPolicyNames` |
| FND-016 | Job runner and scheduler inside the web process | 0 | `contract:IJobRunRecorder`, `contract:JobScheduler` |
| FND-018 | Tailwind standalone build hook | 0 | none |
| FND-020 | End-to-end test harness | 0 | `contract:SiteFixture` |
| FND-023 | Pull request workflow and owned-path check | 0 | none |
| FND-025 | `CLAUDE.md` commands and skeleton verification | 0 | `milestone:skeleton` |
| FND-026 | Cache invalidation listener | 1 | `contract:CacheInvalidationListener` |

## Tasks

### FND-001 Repository files, build configuration, solution and architecture test

- Phase: 0
- Size: L
- Model: senior
- Provides: none
- Depends on: none
- Locks: packages
- Owned paths: `.gitignore`, `.gitattributes`, `content/.gitkeep`, `extension/.gitkeep`, `docs/tasks/done/.gitkeep`, `site/global.json`, `site/nuget.config`, `site/.editorconfig`, `site/Directory.Build.props`, `site/Directory.Build.targets`, `site/Directory.Packages.props`, `site/VirtualEconomyIndex.slnx`, `site/src/*/*.csproj`, `site/src/*/AssemblyMarker.cs`, `site/src/VirtualEconomyIndex.Web/Program.cs`, `site/tests/*/*.csproj`, `site/tests/*/SkeletonTests.cs`, `site/src/*/packages.lock.json`, `site/tests/*/packages.lock.json`, `site/tests/VirtualEconomyIndex.Domain.Tests/Architecture/`
- Read first: `docs/01-decisions.md` sections 0, 2 and 4; `docs/06-architecture.md` sections 2.1, 2.2 and 2.4; this file, "Conventions" and "Choices"

**Goal.** The repository has the layout of decisions section 4 and a solution with every project, which builds with zero warnings and fails when a forbidden project reference is added.

**Steps.**
1. `.gitignore`: `bin/`, `obj/`, `.vs/`, `.idea/`, `*.user`, `TestResults/`, `site/.tools/`, `.env`, `*.env`, `!*.env.example`, `playwright-report/`. `.gitattributes`: `* text=auto eol=lf`, binaries (`*.png`, `*.woff2`, `*.ico`) as `binary`. Empty `content/.gitkeep`, `extension/.gitkeep`, `docs/tasks/done/.gitkeep`. Do not touch `arbitrage/`, `README.md` or `CLAUDE.md`.
2. `site/.editorconfig` (`root = true`, UTF-8, LF, final newline; 4 spaces for C# and Razor, 2 for JSON, YAML and MSBuild files; file-scoped namespaces and `using` outside the namespace as errors; `IDE0005` error; `CA2100`, `EF1002`, `EF1003` errors; `CA1707` off under `site/tests/`).
3. `site/global.json` (newest 10.0 SDK, `rollForward` `latestFeature`); `site/nuget.config` (only nuget.org); `site/Directory.Build.props`: `net10.0`, `Nullable` enable, `ImplicitUsings` enable, `TreatWarningsAsErrors` true, `AnalysisLevel` `latest-recommended`, `EnforceCodeStyleInBuild` true, `RestorePackagesWithLockFile` true, `RestoreLockedMode` true when `$(CI)` is `true`, `TailwindVersion` (newest Tailwind CSS 4 release, used by FND-018). `site/Directory.Build.targets`: copy `Configuration/*.json` to the output and publish folders (`Content` and `None` updates, `PreserveNewest`).
4. `site/Directory.Packages.props` with central management and one `PackageVersion` per package: `Microsoft.EntityFrameworkCore`, `.Relational`, `.Design`, `MySql.EntityFrameworkCore` 10.x, `MySqlConnector`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.Extensions.DependencyModel`, `Microsoft.Extensions.Http.Resilience`, `System.Threading.RateLimiting`, `Microsoft.Extensions.Caching.Hybrid`, `Microsoft.AspNetCore.OpenApi`, `Markdig`, `YamlDotNet`, `HtmlSanitizer`, `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`, `Testcontainers.MySql`, `Microsoft.Playwright`, `Deque.AxeCore.Playwright`, `AngleSharp`, `SkiaSharp`, `SkiaSharp.NativeAssets.Linux.NoDependencies`.
5. Seven source projects under `site/src/`. All use `Microsoft.NET.Sdk` except Web (`Microsoft.NET.Sdk.Web`). References as in "Choices". Data, Worker and Api get `<FrameworkReference Include="Microsoft.AspNetCore.App" />`; Data references the database packages, `Microsoft.Extensions.DependencyModel` and `Microsoft.Extensions.Caching.Hybrid`; Web references `Microsoft.EntityFrameworkCore.Design` (private assets, startup project for `dotnet ef`), `Markdig`, `YamlDotNet`, `HtmlSanitizer`; Api references `Microsoft.AspNetCore.OpenApi`. Each gets `AssemblyMarker.cs` and `InternalsVisibleTo` its test project. Web gets a temporary `Program.cs` (`WebApplication.CreateBuilder(args).Build().Run(); public partial class Program;`), replaced by FND-012.
6. Eight test projects under `site/tests/` (one per source project plus `VirtualEconomyIndex.EndToEnd`), each with xUnit and `Microsoft.Extensions.TimeProvider.Testing`, and `SkeletonTests.cs` holding one passing test. Also: `Mvc.Testing` for Web, Api and Worker tests (the last two also reference Web, see "Choices"); `Testcontainers.MySql` for Data, Worker, Web and Api tests; `Microsoft.Playwright` and no project reference for EndToEnd.
7. `site/VirtualEconomyIndex.slnx` with all fifteen projects. Commit every `packages.lock.json`.
8. `Architecture/ProjectReferenceTests.cs` in Domain.Tests: parse every `site/src/*/*.csproj`; each `ProjectReference` must be in the allowed table of "Choices"; Domain has no package or framework reference; every source folder has a table entry; only Web has a `Program.cs`; no `PackageReference` has a `Version` attribute.
9. Verify: (a) `MySql.EntityFrameworkCore` has a stable 10.x release for Entity Framework Core 10, and whether Pomelo now has one (TECH-3; the provider stays Oracle's; if (a) fails, stop); (b) the database size limit of the owner's simply.com hosting plan, from the simply.com product page (TECH-3).

**Acceptance.**
- [ ] `dotnet sln site/VirtualEconomyIndex.slnx list` prints fifteen projects; `dotnet restore site/VirtualEconomyIndex.slnx --locked-mode` passes.
- [ ] Adding a reference from Api to Web makes the architecture test fail with both names (try, then revert).
- [ ] The completion note lists SDK, Tailwind and package versions and the two Verify results.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Any type other than `AssemblyMarker`. Continuous integration (FND-023). The real `Program.cs` (FND-012).

### FND-005 Module discovery and Web composition contracts

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:IFeatureModule, contract:IEndpointModule, contract:ModuleDiscovery, contract:ISitemapSectionProvider, contract:INavigationEntryProvider
- Depends on: FND-001
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Composition/IFeatureModule.cs`, `site/src/VirtualEconomyIndex.Data/Composition/IEndpointModule.cs`, `site/src/VirtualEconomyIndex.Data/Composition/ModuleDiscovery.cs`, `site/src/VirtualEconomyIndex.Data/Composition/ModuleCatalogue.cs`, `site/src/VirtualEconomyIndex.Web/Seo/Sitemaps/ISitemapSectionProvider.cs`, `site/src/VirtualEconomyIndex.Web/Seo/Sitemaps/SitemapFile.cs`, `site/src/VirtualEconomyIndex.Web/Seo/Sitemaps/SitemapUrl.cs`, `site/src/VirtualEconomyIndex.Web/Components/Navigation/INavigationEntryProvider.cs`, `site/src/VirtualEconomyIndex.Web/Components/Navigation/NavigationEntry.cs`, `site/src/VirtualEconomyIndex.Web/Components/Navigation/NavigationArea.cs`, `site/tests/VirtualEconomyIndex.Data.Tests/Composition/Discovery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Configuration/Data.DiscoveryProbe.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Composition/Contracts/`
- Read first: `docs/06-architecture.md` sections 2.3 and 8 (first paragraph); `docs/01-decisions.md` REPO-3 and TECH-13; this file, "Conventions"

**Goal.** A feature registers services, endpoints, sitemap sections, navigation entries and configuration by adding files in its own folder; the host finds them by assembly scanning, so no task edits `Program.cs` or a shared list.

**Steps.**
1. `IFeatureModule.cs` and `IEndpointModule.cs` (namespace `VirtualEconomyIndex.Data.Composition`) exactly as in architecture section 2.3.
2. `ModuleCatalogue.cs`: `Load()` loads every runtime library of `DependencyContext.Default` whose name starts with `VirtualEconomyIndex.` plus the entry assembly; finds every non-abstract class with a public parameterless constructor implementing `IFeatureModule` or `IEndpointModule`; sorts by full type name (ordinal); creates one instance per class. Also `Load(IEnumerable<Assembly>)` for tests, `ConfigurationFragmentFileNames`, and `Describe()` (one line: module count, type names, fragment names).
3. `ModuleDiscovery.cs`: `AddVirtualEconomyIndexModules(this IHostApplicationBuilder builder)` registers the catalogue as a singleton, inserts every `AppContext.BaseDirectory/Configuration/*.json` (ordinal file-name order, required) **at the front** of the configuration sources so `appsettings*.json`, environment variables and the command line still win, then calls `Register` on every feature module. A second call throws `InvalidOperationException`. `MapVirtualEconomyIndexEndpoints(this IEndpointRouteBuilder endpoints)` calls `MapEndpoints` on every endpoint module in catalogue order.
4. The six Web contract files of architecture section 2.3 (`ISitemapSectionProvider`, `SitemapFile`, `SitemapUrl`, `INavigationEntryProvider`, `NavigationEntry`, `NavigationArea`), each interface with an XML comment: "Register implementations as scoped services from the feature's own module. Never add to a central list." The rest of those two folders belongs to workstreams SEO and DES.
5. Tests: `ModuleCatalogueTests` (ordinal order; abstract and constructor-less modules skipped; one class implementing both interfaces is created once); `ModuleDiscoveryTests` (the fragment `Data.DiscoveryProbe.json` with `DiscoveryProbe:Value` = `fragment` reaches the output folder and is loaded; an environment variable overrides it; a second call throws); `ContractShapeTests` in Web.Tests pinning the six types' members.

**Acceptance.**
- [ ] Signatures equal architecture section 2.3.
- [ ] `site/tests/VirtualEconomyIndex.Data.Tests/bin/Debug/net10.0/Configuration/Data.DiscoveryProbe.json` exists after a build.
- [ ] The build and test commands pass.

**Out of scope.** Calling these from `Program.cs` (FND-012). Job contracts (FND-006). Sitemap and navigation implementations (SEO, DES).

### FND-006 Background job contracts and schedule reader

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:IBackgroundJob, contract:IBackgroundJobSource, contract:AddBackgroundJob
- Depends on: FND-005
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Scheduling/IBackgroundJob.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/IBackgroundJobSource.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobContext.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobResult.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobScheduleOptions.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobScheduleReader.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobConfigurationException.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/BackgroundJobServiceCollectionExtensions.cs`, `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Contracts/`
- Read first: `docs/06-architecture.md` sections 2.3 (background job), 4.1 and 8 (keys `Jobs:*`); `docs/tasks/ING-ingestion-and-calculation.md` "Rules for every task in this file" rule 3; this file, "Conventions"

**Goal.** The contract every job implements, the method every job module calls, and the reader that turns `Jobs:<Name>` into a schedule.

**Steps.**
1. Namespace `VirtualEconomyIndex.Worker.Scheduling`: `IBackgroundJob`, `JobContext`, `JobResult`, `IBackgroundJobSource` exactly as in architecture section 2.3.
2. `BackgroundJobServiceCollectionExtensions.cs`: `AddBackgroundJob<TJob>()` registers `TJob` scoped and as `IBackgroundJob`; `AddBackgroundJobSource<TSource>()` likewise; a second registration of the same type is ignored.
3. `JobScheduleOptions.cs` (record: `Name`, `Enabled`, `IntervalSeconds`, `DailyAtUtc`, `TimeoutSeconds`, `StartupDelaySeconds`, `RunAtStartup`, `DaysOfWeek`, `DayOfMonth`) and `JobScheduleReader.Read(IConfiguration, string jobName)`. A name with `:` (`ConnectorPollingJob:Skinport`) addresses the nested section. Defaults: `Enabled` true, `TimeoutSeconds` 600, `StartupDelaySeconds` 10, `RunAtStartup` false. `JobConfigurationException` naming job and key when: the section is missing; neither or both of `IntervalSeconds` and `DailyAtUtc`; `IntervalSeconds` below 1; `DailyAtUtc` not `HH:mm`; `TimeoutSeconds` below 1; `DaysOfWeek` or `DayOfMonth` without `DailyAtUtc` or together; a day name that is not English; `DayOfMonth` outside 1 to 28. For `ConnectorPollingJob:<Connector>` with no interval, use `Connectors:<Connector>:PollingIntervalSeconds`.
4. `GetNextRunUtc(nowUtc, lastRunStartedAtUtc, schedulerStartedAtUtc)`: interval jobs first run after the startup delay, then every interval (never replaying missed ticks); daily jobs run at the next matching time, and also after the startup delay when `RunAtStartup` is true.
5. Tests: every rule of steps 3 and 4 with in-memory configuration and fixed times, including a `Monday` job asked on a Tuesday, a `DayOfMonth` 1 job across a year end, and double registration.

**Acceptance.**
- [ ] A missing `Jobs:<Name>` section throws `JobConfigurationException` containing the job name.
- [ ] The build and test commands pass.

**Out of scope.** Running jobs and the scheduler (FND-016). Real jobs (workstream ING).

### FND-009 Database context, migrator, host commands and local database

- Phase: 0
- Size: L
- Model: senior
- Provides: contract:VirtualEconomyIndexDbContext, contract:DatabaseMigrator, contract:IPostMigrationStep, contract:IHostCommand
- Depends on: FND-005
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Context/`, `site/src/VirtualEconomyIndex.Data/Composition/Migration/`, `site/src/VirtualEconomyIndex.Data/Composition/Commands/`, `site/src/VirtualEconomyIndex.Data/Configuration/Data.Database.json`, `site/.config/dotnet-tools.json`, `infrastructure/compose.development.yaml`, `infrastructure/development.env.example`, `infrastructure/mysql/development/`, `site/tests/VirtualEconomyIndex.Data.Tests/Context/`, `site/tests/VirtualEconomyIndex.Data.Tests/Composition/Commands/`, `site/tests/VirtualEconomyIndex.Data.Tests/ProviderVerification/`
- Read first: `docs/06-architecture.md` sections 2.4, 8 (keys `ConnectionStrings:*` and `Database:*`) and 9.1; `docs/07-data-model.md` sections 0 and 6; `docs/01-decisions.md` TECH-3, TECH-9 and REPO-4; this file, "Conventions" and "Choices"

**Goal.** The empty context every later task fills through entity configurations, the migrator that runs at application start, a command contract for one-off runs, a local MySQL, and proof that the provider works on MySQL 8.4.

**Steps.**
1. `infrastructure/compose.development.yaml`: service `mysql`, image `mysql:8.4.<patch>` pinned, database and user `virtualeconomyindex`, port `127.0.0.1:3307:3306`, a named volume, `conf.d` with `local_infile=ON`, `default-time-zone='+00:00'`, `utf8mb4` and `utf8mb4_0900_ai_ci`, `ngram_token_size=2`; an initialise script granting the user `virtualeconomyindex\_%` databases. `development.env.example` with `development-only` passwords.
2. `Context/`: `SnakeCaseNamer`, `SnakeCaseNamingConvention` (explicit names win), `VirtualEconomyIndexDbContext` with **no `DbSet`**, `ApplyConfigurationsFromAssembly`, Unicode strings and `decimal(18,4)` by default; `DatabaseOptions` (`Database:CommandTimeoutSeconds` 30, `Database:MigrateAtStart` false in `Data.Database.json`); `DatabaseModule` registering the context with `UseMySQL` and a singleton `MySqlConnector.MySqlDataSource` from `ConnectionStrings:VirtualEconomyIndex`, failing at start when it is missing or lacks `AllowLoadLocalInfile=true`; `DesignTimeDbContextFactory`. Pin `dotnet-ef` in `site/.config/dotnet-tools.json`.
3. `Composition/Migration/`: `IPostMigrationStep` (`Order`, `ExecuteAsync`); `DatabaseMigrator.RunAsync(IServiceProvider, CancellationToken)` takes `GET_LOCK('<database>:migrations', 120)` on a dedicated connection, migrates, runs post-migration steps by `Order` then type name, releases the lock, returns the count applied; `MigrateDatabaseAtStartAsync(this WebApplication app)` runs it when `Database:MigrateAtStart` is true, logs `Critical` and rethrows on failure so the process exits.
4. `Composition/Commands/`: `IHostCommand` (`Name`, `ExecuteAsync(arguments, token)` returning an exit code); `HostCommandRunner.TryRunAsync(IHost, string[])` returns `null` unless `arguments[0]` is `--<Name>` of a registered command; duplicate names throw; `MigrateHostCommand` (`migrate`) and its module.
5. Tests: naming unit tests; a missing connection string fails with the expected message; command runner cases. Provider verification (integration, Testcontainers `mysql:8.4`): (a) migrate on an empty database and two concurrent `RunAsync` calls; (b) Identity stores with `long` keys; (c) `snake_case` columns and types in `information_schema`; (d) `MySqlBulkCopy` ignoring duplicate keys; (e) one connection string works for both drivers.
6. By hand: `dotnet ef migrations add Probe --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web` creates a migration; then remove it. **Commit no migration** (workstream DAT owns `Migrations/`).

**Acceptance.**
- [ ] `grep -c "DbSet<" site/src/VirtualEconomyIndex.Data/Context/VirtualEconomyIndexDbContext.cs` prints 0; no file under `Migrations/`.
- [ ] Tests (a) to (e) pass; the completion note has one "Verified facts" line per letter and the local MySQL settings read back with `SELECT @@local_infile, @@time_zone, @@collation_server`.
- [ ] The build and test commands pass.

**Out of scope.** Entities and migrations (workstream DAT). Calling the migrator from `Program.cs` (FND-012). `--run-job` (FND-016).

### FND-012 Web host, health, logging and placeholder home page

- Phase: 0
- Size: L
- Model: senior
- Provides: contract:HealthEndpoints
- Depends on: FND-009
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Program.cs`, `site/src/VirtualEconomyIndex.Web/appsettings.json`, `site/src/VirtualEconomyIndex.Web/appsettings.Development.json`, `site/src/VirtualEconomyIndex.Web/Properties/launchSettings.json`, `site/src/VirtualEconomyIndex.Web/Hosting/`, `site/src/VirtualEconomyIndex.Web/Features/PlaceholderHomePage/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.PlaceholderHomePage.json`, `site/src/VirtualEconomyIndex.Data/Composition/Hosting/`, `site/tests/VirtualEconomyIndex.Web.Tests/Hosting/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/PlaceholderHomePage/`
- Read first: `docs/06-architecture.md` sections 2.3, 3.1, 3.3, 3.7, 3.8 (health) and 9.1; `docs/01-decisions.md` MIN-2, HOST-2, HOST-7, TECH-2, TECH-4 and TECH-12; this file, "Conventions" and "Choices"

**Goal.** The one `Program.cs`, written once. The application migrates at start, answers `/health`, logs JSON lines to standard output and shows a placeholder home page, so workstream OPS can deploy it the same day.

**Steps.**
1. `Data/Composition/Hosting/HostDefaults.cs`: `AddVirtualEconomyIndexHostDefaults(this IHostApplicationBuilder builder)`: `TimeProvider.System`; logging cleared, then `AddJsonConsole` (Coordinated Universal Time timestamps, scopes included) except in `Development` (simple console); `Microsoft.AspNetCore` and `Microsoft.EntityFrameworkCore` at `Warning`; then `AddVirtualEconomyIndexModules()`. `Telemetry.cs` with `ActivitySource` and `Meter` named `VirtualEconomyIndex` (used by workstream ING; nothing exports them yet).
2. `Hosting/WebHostServiceCollectionExtensions.cs` (`AddWebHostServices`): Razor Pages, lowercase URLs with trailing slash, localisation with the fixed culture `en-US` and no request culture providers, output cache, rate limiter shell, authentication, authorisation, anti-forgery, `HybridCache`, problem details, data protection keys in `DataProtection:KeysDirectory` when set, forwarded headers (`X-Forwarded-For`, `X-Forwarded-Proto`) from `ForwardedHeaders:KnownNetworks`. `Hosting/HostPipelineStartupFilter.cs`: forwarded headers, exception handler `/errors/500/`, status code pages `/errors/{0}/`.
3. `Hosting/HealthEndpoints.cs`: `MapVirtualEconomyIndexHealthEndpoints()` maps `GET /health`: 200 `{"status":"healthy"}` when the database answers and no migration is pending, otherwise 503 `{"status":"unhealthy","reason":"<text>"}`; `Cache-Control: no-store`; no rate limiting, no output cache, anonymous.
4. `Program.cs`: create builder; `AddServerHeader = false`; `AddWebHostServices`; `AddVirtualEconomyIndexHostDefaults`; build; log `ModuleCatalogue.Describe()`; `HostCommandRunner.TryRunAsync` (return its code when not null); `await app.MigrateDatabaseAtStartAsync()`; static files; routing; localisation; rate limiter; authentication; authorisation; anti-forgery; output cache; `MapRazorPages`; `MapVirtualEconomyIndexEndpoints`; `MapVirtualEconomyIndexHealthEndpoints`; run. End with `public partial class Program;`.
5. `appsettings.json`: known networks `127.0.0.0/8`, `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`; `Database:MigrateAtStart` true; `AllowedHosts` `*`. `appsettings.Development.json`: the local connection string of architecture section 9.1; `Jobs:Enabled` false. `launchSettings.json`: `http://localhost:5080`.
6. `Features/PlaceholderHomePage/` (the pattern every feature copies, with a `README.md` of at most 30 lines): options (`PlaceholderHomePage:Enabled`, `Title`, `Message` in `Web.PlaceholderHomePage.json`), `PlaceholderHomePageServiceCollectionExtensions`, a module implementing `IFeatureModule` and `IEndpointModule` that maps `GET /` to a small static HTML document (title, message, `<meta name="robots" content="noindex">`, no script, no cookie) with route order 1000, so a Razor page at `/` wins.
7. Tests with `WebApplicationFactory<Program>`, `Database:MigrateAtStart` false and `Jobs:Enabled` false: `/health` is 503 with a closed database port, and 200 after migrating a Testcontainers MySQL (integration); no `Server` and no `Set-Cookie` header; `/` returns the placeholder with status 200; the `/` endpoint in `EndpointDataSource` has order 1000; the culture is `en-US` whatever `Accept-Language` says; in `Production` each log line parses as JSON.

**Acceptance.**
- [ ] `dotnet run --project site/src/VirtualEconomyIndex.Web` with the local database migrates and `curl -i http://localhost:5080/health` answers 200; `/` shows the placeholder.
- [ ] `Program.cs` holds no feature registration other than the calls of step 4.
- [ ] The build and test commands pass.

**Out of scope.** Security headers and rate limit policies (FND-014). Jobs (FND-016). Layout and error pages (workstream DES). Container and deployment (workstream OPS).

### FND-014 Security headers and rate limiting

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:RateLimitingPolicyNames
- Depends on: FND-012
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/SecurityHeaders/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SecurityHeaders.json`, `site/src/VirtualEconomyIndex.Web/Features/RateLimiting/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.RateLimiting.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/SecurityHeaders/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/RateLimiting/`
- Read first: `docs/06-architecture.md` sections 3.8 and 8 (keys `Security:*`, `RateLimiting:*`, `Advertising:Enabled`); `docs/01-decisions.md` HOST-2 and MIN-2; this file, "Conventions"

**Goal.** Every response carries the security headers of architecture section 3.8, and the named rate limiters exist with defaults in configuration, keyed on the client address that Caddy forwards.

**Steps.**
1. Security headers, built from `Security:*` options: `Strict-Transport-Security` (only over `https`), `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy`, and the content security policy of section 3.8 **without** the Cloudflare script and connect sources (HOST-2: no Cloudflare). Steam image hosts in `Security:ImageSources` (verify against one real item image URL). `Additional*Sources` are appended only when `Advertising:Enabled` is true. A startup filter adds the middleware; a module registers it.
2. `RateLimitingPolicyNames.cs`: `Pages`, `Search`, `SignIn`, `MagicLink`, `AccountWrite`, `InventoryLookup`, `NewsletterSignUp`, `ShareCard`. `Web.RateLimiting.json` holds every default of section 3.8; start fails when a name has no entry.
3. The global limiter applies `Pages` per client address (`HttpContext.Connection.RemoteIpAddress` after the forwarded headers middleware; no `CF-Connecting-IP`) to every request except `/health`. Named policies for the rest. Rejections: 429 with `Retry-After` and `Cache-Control: no-store`. `IRateLimitGate` (`TryAcquireAsync(limiterName, partitionKey, token)`) for limits keyed inside a handler (`MagicLink`, workstream ACC).
4. Tests: policy text with advertising off and on; headers present on `/health`, a 404 and `/`; the fourth request with `Pages` set to 3 is 429; `/health` is never limited; two forwarded addresses have separate budgets; the gate refuses the fourth `MagicLink` call within an hour.

**Acceptance.**
- [ ] `curl -sI http://localhost:5080/` shows the four fixed headers and `Content-Security-Policy`.
- [ ] Every limit and source list comes from configuration.
- [ ] The build and test commands pass.

**Out of scope.** Applying policies to real pages (WEB, ACC). API key limits (workstream API).

### FND-016 Job runner and scheduler inside the web process

- Phase: 0
- Size: L
- Model: senior
- Provides: contract:IJobRunRecorder, contract:JobScheduler
- Depends on: FND-006, FND-012
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Scheduling/Running/`, `site/src/VirtualEconomyIndex.Worker/Scheduling/Hosting/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Scheduling.json`, `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Running/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Hosting/`
- Read first: `docs/06-architecture.md` sections 2.3 (background job) and 4.1; `docs/07-data-model.md` section 2.6 (table `job_runs`); `docs/01-decisions.md` TECH-4 and MIN-2; this file, "Conventions" and "Choices"

**Goal.** When `Jobs:Enabled` is true, the web process runs every registered job on its schedule, records each run in `job_runs`, never overlaps a job, and survives failures. `--run-job <Name>` runs one job and exits.

**Steps.**
1. `Running/`: `JobRunStatusNames` (`Running`, `Succeeded`, `Failed`, `Skipped`); `IJobRunRecorder` (`StartAsync`, `CompleteAsync`, `RecordSkippedAsync`, `GetPreviousSuccessStartedAtUtcAsync`) and `MySqlJobRunRecorder` (parameterised SQL through `MySqlDataSource` on the columns of data model section 2.6; no entity class); `IJobLock` and `MySqlJobLock` (`GET_LOCK('<database>:job:<Name>', 0)`, hashed when over 64 characters); `JobRunner.RunOnceAsync`: lock or record `Skipped`; insert `Running`; resolve the job in a new scope; run with a token cancelled after `TimeoutSeconds` or at shutdown; record `Succeeded` or `Failed`; log `Error` on failure and `Critical` from the third consecutive failure; never rethrow except at shutdown. Metrics `virtualeconomyindex.job.duration` and `virtualeconomyindex.job.runs` on `Telemetry.Meter`.
2. `Hosting/`: `JobRegistry` (all `IBackgroundJob` services plus every `IBackgroundJobSource`; duplicate names throw); `JobScheduler` (`BackgroundService`) reads every schedule before starting, so a job without configuration stops the application at start with its name; one `PeriodicTimer` loop per enabled job on the injected `TimeProvider`; the schedule is re-read before each run; a loop error is logged and the loop continues. `RunJobHostCommand` (`run-job`): exit 0 succeeded, 1 failed, 2 skipped, 3 unknown or missing name. `SchedulingModule` always registers runner, registry and command, and registers `JobScheduler` only when `Jobs:Enabled` is true.
3. `Worker.Scheduling.json`: `Jobs:Enabled` true, `Scheduling:TickSeconds` 1.
4. Tests with fakes and `FakeTimeProvider`: success, failure, three failures, held lock, time-out; an interval job runs at 10, 70 and 130 seconds; a long job never overlaps; a disabled job never runs; a daily job at `03:00`; a missing section stops start; with `Jobs:Enabled` false no scheduler is registered; the four exit codes. Integration (Testcontainers, `job_runs` created from data model section 2.6): recorder rows and lock behaviour, including a second database on the same server not being blocked.

**Acceptance.**
- [ ] `dotnet run --project site/src/VirtualEconomyIndex.Web -- --run-job NoSuchJob` exits 3 and lists the known names.
- [ ] The build and test commands pass.

**Out of scope.** Real jobs (ING, ACC, GRO). The `JobRun` entity and its migration (DAT). Pruning `job_runs` (ING).

### FND-018 Tailwind standalone build hook

- Phase: 0
- Size: M
- Model: standard
- Provides: none
- Depends on: FND-012
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/VirtualEconomyIndex.Web.csproj`, `site/build/tailwind-checksums.txt`, `site/build/README.md`
- Read first: `docs/09-interface-design-system.md` section 9.1 ("Build" paragraph); `docs/01-decisions.md` TECH-5 and TECH-6; this file, "Conventions"

**Goal.** Building or publishing the Web project runs the Tailwind CSS 4 standalone binary with no Node.js, so workstream DES only adds style files.

**Steps.**
1. In the Web project file: `TailwindToolsDirectory` = `site/.tools/tailwindcss/$(TailwindVersion)/`; `TailwindAssetName` chosen from the build machine (Linux x64 and arm64, with `-musl` when `/etc/alpine-release` exists; macOS x64 and arm64; Windows x64). Verify the names on the release page.
2. `site/build/tailwind-checksums.txt`: one `<sha256>  <asset>` line per asset, from the release's checksum file.
3. Target `DownloadTailwindBinary`: skipped when present; downloads, checks the hash with `VerifyFileHash` (mismatch deletes the file and fails with "Tailwind binary checksum mismatch"), `chmod +x` outside Windows.
4. Target `BuildTailwindStyleSheet` (this exact name; DES attaches targets before and after it), conditioned on `Styles/site.css` existing (otherwise it prints "Styles/site.css not found; style sheet build skipped"): runs `--input Styles/site.css --output wwwroot/styles/site.css --minify`, with inputs `Styles/**/*.css`, `Pages/**/*.cshtml`, `Components/**/*.cshtml`, `Components/**/*.cs`. It runs before static web assets are resolved (verify the target name in the installed SDK) and adds the output to `Content`, so a clean publish contains it.
5. `site/build/README.md` (at most 20 lines): how to change the version and checksums.
6. By hand, then remove the probe: a `Styles/site.css` with `@import "tailwindcss";` and `dotnet publish site/src/VirtualEconomyIndex.Web -c Release -o /tmp/web-publish` produce a minified `wwwroot/styles/site.css`.

**Acceptance.**
- [ ] Without `Styles/site.css` the build passes and prints the skip message.
- [ ] A changed checksum fails the build with the mismatch message (try, then revert).
- [ ] `git status` shows nothing under `site/.tools/`, `Styles/` or `wwwroot/`.

**Out of scope.** Style files and the CSS budget check (DES-001).

### FND-020 End-to-end test harness

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:SiteFixture
- Depends on: FND-012
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.EndToEnd/Shared/`, `site/tests/VirtualEconomyIndex.EndToEnd/Smoke/`, `site/tests/VirtualEconomyIndex.EndToEnd/SkeletonTests.cs`
- Read first: `docs/06-architecture.md` section 12; `docs/01-decisions.md` TECH-2 and TECH-8; this file, "Conventions"

**Goal.** A Playwright fixture that starts the real application and one browser, so each page task adds one smoke test class and nothing else.

**Steps.**
1. `Shared/SiteFixture.cs` (`IAsyncLifetime`): when `END_TO_END_BASE_ADDRESS` is set, use it; otherwise start `dotnet run --project src/VirtualEconomyIndex.Web --no-build --no-launch-profile --urls http://127.0.0.1:5198` from the `site/` folder with `ASPNETCORE_ENVIRONMENT=Development`, wait up to 90 seconds for `GET /health` to answer 200 (it needs the local or continuous-integration database), and stop the process tree on dispose. It owns one headless Chromium and offers `NewPageAsync(bool javaScriptEnabled = true)` (locale `en-US`, viewport 1280 by 900). A missing browser fails with the install command.
2. `Shared/SiteCollection.cs` (`[CollectionDefinition("Site")]`).
3. `Smoke/PlaceholderHomePageSmokeTests.cs`, trait `EndToEnd`: `/` shows the placeholder title with JavaScript on and off; `/health` answers 200 with no `Set-Cookie`.
4. Delete `SkeletonTests.cs`; keep the run of `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` green (keep one untagged `Shared/ProjectLoadsTests.cs` if zero matching tests is an error).

**Acceptance.**
- [ ] With the local database running, `dotnet test site/tests/VirtualEconomyIndex.EndToEnd` passes and nothing listens on port 5198 afterwards.
- [ ] The filtered unit run starts no browser.

**Out of scope.** Visual and accessibility tests (DES). Page smoke tests (each page task).

### FND-023 Pull request workflow and owned-path check

- Phase: 0
- Size: M
- Model: senior
- Provides: none
- Depends on: FND-001
- Locks: infrastructure
- Owned paths: `.github/workflows/build-and-test.yml`, `.github/scripts/`, `.github/pull_request_template.md`
- Read first: `docs/tasks/README.md` (task format, field rules, completion note); `docs/01-decisions.md` REPO-2, REPO-4, REPO-5, TECH-8 and HOST-5; this file, "Conventions"

**Goal.** Every pull request is built and tested by one workflow, and a script fails it when it changes a file outside its task's owned paths. REPO-2: a green run is enough to merge, except for `senior` tasks, which also need a review.

**Steps.**
1. `.github/scripts/check_owned_paths.py` (standard library only): `--branch`, `--base`, `--changed-file` (repeatable, for tests). Branch `task/<code>-<number>-<name>`; branches starting `dependabot/` or `planning/` skip. Read the task's `Owned paths` and `Locks` from `docs/tasks/<CODE>-*.md` at the base ref. Folder paths end with `/`; `*` matches with `fnmatch`. Always allowed: `docs/tasks/done/<TASK-ID>.md` and any `packages.lock.json`. `Directory.Packages.props` needs `packages`; a new file under `Data/Migrations/` needs `schema`; `.github/workflows/` needs `infrastructure`. The completion note must be present. Print each offending path and exit 1.
2. `.github/scripts/tests/test_check_owned_paths.py` (`unittest`, at least 12 cases: folder, file, pattern, `none`, completion note, lock file, three lock rules, bad branch, skipped branch, shared prefix rejected).
3. `.github/workflows/build-and-test.yml`, trigger `pull_request`, `contents: read`, cancel superseded runs, actions pinned to commit hashes, jobs with `timeout-minutes: 15`:
   - `owned-paths`: run the unit tests, then the script with `--base origin/${{ github.base_ref }}`.
   - `build-and-test` (`CI=true`): restore locked, `dotnet format --verify-no-changes`, `dotnet build -warnaserror`, unit tests, integration tests (Testcontainers uses the runner's Docker); then `shellcheck` and each `infrastructure/tests/test-*.sh` when such files exist.
   - `end-to-end`: only when a `.cs` file under `site/tests/VirtualEconomyIndex.EndToEnd/` contains `Trait("Category", "EndToEnd")` (checked in a first step); Playwright container matching the `Microsoft.Playwright` version; service `mysql:8.4` with the development credentials; `ConnectionStrings__VirtualEconomyIndex` set; build; `dotnet test site/tests/VirtualEconomyIndex.EndToEnd --filter "Category=EndToEnd"` (the application migrates at start).
   - `build-and-test-result`: needs all, `if: always()`, fails unless each needed job succeeded or was skipped by its condition. This is the check name the owner may mark as required.
4. `.github/pull_request_template.md`: task line, what changed, checklist (one task, owned paths only, completion note, build, tests, no secret).

**Acceptance.**
- [ ] The workflow is green on this task's pull request; the completion note lists each job's duration.
- [ ] A scratch branch `task/fnd-023-probe` editing `README.md` fails in `owned-paths` (close it unmerged).
- [ ] `python3 -m unittest discover -s .github/scripts/tests` passes.

**Out of scope.** Deployment (`.github/workflows/deploy.yml`, workstream OPS). Secret scanning and Dependabot (not used at launch, MIN-6).

### FND-025 `CLAUDE.md` commands and skeleton verification

- Phase: 0
- Size: S
- Model: senior
- Provides: milestone:skeleton
- Depends on: FND-014, FND-016, FND-018, FND-020, FND-023
- Locks: none
- Owned paths: `CLAUDE.md`, `site/README.md`
- Read first: `docs/01-decisions.md` in full; `docs/tasks/README.md`; `docs/tasks/DAT-data-platform.md` "What the skeleton is assumed to provide"; `docs/tasks/ING-ingestion-and-calculation.md` "Rules for every task in this file"; this file in full

**Goal.** From a clean clone of `main`, prove that the skeleton does what the other workstreams assume, and write the real commands into `CLAUDE.md`. Merging this opens the parallel waves.

**Steps.**
1. In `CLAUDE.md`, replace only the "Commands" section (keep every rule): restore, build, format check, unit and integration tests, end-to-end tests with the browser install command, owned-path check, local database start and reset, `dotnet run --project site/src/VirtualEconomyIndex.Web`, `-- --migrate`, `-- --run-job <Name>`. Name the pattern folder `site/src/VirtualEconomyIndex.Web/Features/PlaceholderHomePage/`.
2. `site/README.md` (at most 60 lines): local development from architecture section 9.1, corrected to the one-application shape; a table of the projects with one line each; which commands do not exist yet and which workstream adds them (`--seed-sample-data`, DAT).
3. Run every command of both files from a clean clone and record exit code and duration. Check and tick: fifteen projects and the architecture test; each contract of this file exists at the path its task names; a probe fragment `Configuration/Worker.Probe.json` is loaded; a probe job registered with `AddBackgroundJob` runs on its interval and writes a `job_runs` row (table created by hand), and without its section the application stops at start naming it (then delete probes); `BuildTailwindStyleSheet` is skipped without `Styles/site.css`; the workflow is green on the latest merged pull request.
4. Compare with the two "assumed" sections named under "Read first"; list every difference under "Follow-up needed" without fixing it.

**Acceptance.**
- [ ] Every command in `CLAUDE.md` and `site/README.md` was run; results are in the completion note.
- [ ] Every line of step 3 is ticked; if one fails, report which FND task to correct and do not merge.

**Out of scope.** Fixing defects (the owning task does). Deployment (OPS).

### FND-026 Cache invalidation listener

- Phase: 1
- Size: M
- Model: senior
- Provides: contract:CacheInvalidationListener
- Depends on: milestone:skeleton, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Composition/CacheInvalidation/`, `site/src/VirtualEconomyIndex.Data/Configuration/Data.CacheInvalidation.json`, `site/tests/VirtualEconomyIndex.Data.Tests/Composition/CacheInvalidation/`
- Read first: `docs/06-architecture.md` sections 3.2, 3.3 and 3.4; `docs/07-data-model.md` section 2.6 (table `cache_invalidation_events`); `docs/01-decisions.md` MIN-2 and HOST-2; this file, "Conventions"

**Goal.** Cached pages and queries are evicted within 15 seconds after a job writes a cache invalidation event. Jobs and pages run in the same process (MIN-2), so the listener is a hosted service in that process; no other process needs it.

**Steps.**
1. `CacheInvalidationOptions.cs` (section `CacheInvalidation`): `ListenerEnabled` (true), `PollingIntervalSeconds` (15, range 1 to 300), `MaximumEventsPerPoll` (2000) in `Data.CacheInvalidation.json`.
2. `ICacheInvalidationEventReader` and `CacheInvalidationEventReader` (scoped): newest identifier, and events after an identifier ordered by `identifier`, with parameterised SQL through the context.
3. `CacheInvalidationListener.cs` (`BackgroundService`): remember the newest identifier at start; every interval (a `PeriodicTimer` on `TimeProvider`) read newer events and, per distinct tag, call `HybridCache.RemoveByTagAsync` and, when registered, `IOutputCacheStore.EvictByTagAsync`; a failure is logged at `Warning` and the loop continues, with one `Error` after 5 failures in a row.
4. `CacheInvalidationServiceCollectionExtensions.cs` and `CacheInvalidationModule.cs`: bind options, register the reader, register the listener only when enabled.
5. Tests: events before start ignored; two events with one tag evict once; a cached `HybridCache` entry is recomputed after its tag's event; a failing reader does not stop the loop; disabled means no hosted service. One integration test reads an inserted row.

**Acceptance.**
- [ ] With the application running locally, an inserted event with tag `content` evicts a page cached with that tag within 15 seconds (once workstream SEO's output cache policies exist; until then the unit tests are the proof and the completion note says so).
- [ ] The build and test commands pass.

**Out of scope.** Writing events (`contract:ICacheInvalidationEventWriter`, ING). Deleting old events (`DataRetentionJob`, ING).
