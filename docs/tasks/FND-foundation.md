# FND: Foundation

## Purpose

This workstream builds the smallest skeleton that lets the site go live in week 1 and lets other workstreams work in parallel (decision section 0, MIN-1 to MIN-3). It creates the solution with every project of decisions section 4, the self-registration contracts (REPO-3), the database context and migrator, the one deployable application `VirtualEconomyIndex.Web`, the step-based background job runner that runs inside it (TECH-4), the pull request workflow and `CLAUDE.md` commands.

There is **one host**. `VirtualEconomyIndex.Web` is the only project with a `Program.cs`. It serves pages, maps the `/api/` endpoints of the class library `VirtualEconomyIndex.Api` (they are ordinary `IEndpointModule` classes, found by discovery), and runs the jobs of the class library `VirtualEconomyIndex.Worker` in bounded steps when the simply.com URL cron calls `GET /jobs/run` (TECH-4). There are no hosted services and no timers: shared IIS hosting stops and recycles the process when it chooses (HOST-1). The application is published self-contained for `win-x86` with out-of-process hosting and runs under IIS on the simply.com suite. Migrations run at application start.

**Fast path to the live site.** FND-001, FND-005, FND-009 and FND-012 are a strict chain; after FND-012 the site can be published to simply.com by workstream OPS (OPS-001 and OPS-022 give `milestone:production-live`). FND-023 (pull request workflow) starts right after FND-001 and runs beside the chain. FND-006, FND-014, FND-016, FND-018 and FND-020 run after FND-012, in parallel where their dependencies allow. FND-025 checks everything and provides `milestone:skeleton`. FND-026 waits for a table of workstream DAT.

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
| Named MySQL locks | Lock names start with the database name (`<database>:migrations`, `<database>:jobs:run`), because the simply.com MySQL server is shared with other databases and named locks are server-wide |
| Health | One public route `GET /health` (database reachable and no pending migration), called by the publish workflow after every upload (HOST-5, HOST-7) |
| Logging | There is no console on shared hosting (HOST-7). In `Production`, `Warning` and above go to the `application_log` table through a small logger provider (architecture section 9.7); in `Development`, the simple console. No Sentry, no OpenTelemetry exporter (MIN-6) |
| Publishing settings | `<AspNetCoreHostingModel>InProcess</AspNetCoreHostingModel>` always (HOST-1: the suite's other application is the out-of-process one); `RuntimeIdentifier` `win-x86` and `SelfContained` true only when publishing (`'$(_IsPublishing)' == 'true'`) and in the Visual Studio publish profile, because a fixed Windows runtime identifier would make every Linux build and test in continuous integration produce a Windows executable (HOST-1, HOST-5) |
| Tables the job runner and logger use | `job_runs`, `job_state` and `application_log` are created by migrations of workstream DAT, which starts after `milestone:skeleton`, so FND tasks cannot depend on them. FND code reads and writes them with parameterised SQL, tolerates their absence (a clear error on `/jobs/run`, a counted and swallowed failure in the logger), and FND tests create them by hand from the columns in `docs/07-data-model.md` section 2.6 and architecture sections 4.1 and 9.7 |
| Placeholder home page | A sample feature maps `GET /` with a low route priority, so the first real home page of workstream WEB replaces it without editing it (FND-012) |
| Job schedule extras | `DaysOfWeek`, `DayOfMonth` and `RunAtStartup` are kept because workstream ING relies on them. `StartupDelaySeconds` is accepted and ignored (architecture section 4.1), so existing fragments stay valid |

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| FND-001 | Repository files, build configuration, solution and architecture test | 0 | none |
| FND-005 | Module discovery and Web composition contracts | 0 | `contract:IFeatureModule`, `contract:IEndpointModule`, `contract:ModuleDiscovery`, `contract:ISitemapSectionProvider`, `contract:INavigationEntryProvider` |
| FND-006 | Background job contracts and schedule reader | 0 | `contract:IBackgroundJob`, `contract:IBackgroundJobSource`, `contract:AddBackgroundJob` |
| FND-009 | Database context, migrator, host commands and local database | 0 | `contract:VirtualEconomyIndexDbContext`, `contract:DatabaseMigrator`, `contract:IPostMigrationStep`, `contract:IHostCommand` |
| FND-012 | Web host, health, logging and placeholder home page | 0 | `contract:HealthEndpoints` |
| FND-014 | Security headers and rate limiting | 0 | `contract:RateLimitingPolicyNames` |
| FND-016 | Job runner and `/jobs/run` endpoint | 0 | `contract:IJobRunRecorder`, `contract:JobScheduler` |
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
1. `.gitignore`: `bin/`, `obj/`, `.vs/`, `.idea/`, `*.user`, `TestResults/`, `site/.tools/`, `.env`, `*.env`, `!*.env.example`, `playwright-report/`. `.gitattributes`: `* text=auto eol=lf`, binaries (`*.png`, `*.woff2`, `*.ico`) as `binary`. Empty `content/.gitkeep`, `extension/.gitkeep`, `docs/tasks/done/.gitkeep`. Do not touch the folder of the other plan, `README.md` or `CLAUDE.md`.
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
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Scheduling/IBackgroundJob.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/IBackgroundJobSource.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobStepContext.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobStepResult.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobScheduleOptions.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobProgressSnapshot.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobScheduleReader.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobConfigurationException.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/BackgroundJobServiceCollectionExtensions.cs`, `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Contracts/`
- Read first: `docs/06-architecture.md` sections 2.3 (background job), 4.1 and 8 (keys `Jobs:*`); `docs/01-decisions.md` TECH-4; `docs/tasks/ING-ingestion-and-calculation.md` "Rules for every task in this file" rule 3; this file, "Conventions" and "Choices"

**Goal.** The contract every job implements (one bounded step that returns whether the run is complete and what state to save), the method every job module calls, and the reader that turns `Jobs:<Name>` into a schedule and says whether a job is due.

**Steps.**
1. Namespace `VirtualEconomyIndex.Worker.Scheduling`: `IBackgroundJob` (`Name`, `Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)`), `JobStepContext`, `JobStepResult` (with the static factories `Completed` and `Continue`) and `IBackgroundJobSource` exactly as in architecture section 2.3. `JobStepResult` rejects a `SavedState` longer than 4,000 characters and a `Continue` without saved state with `ArgumentException`. Each type has an XML comment that says: a step must finish before `DeadlineUtc`; a step may be repeated with the same `SavedState` after a recycle, so every write must be idempotent (TECH-4).
2. `BackgroundJobServiceCollectionExtensions.cs`: `AddBackgroundJob<TJob>()` registers `TJob` scoped and as `IBackgroundJob`; `AddBackgroundJobSource<TSource>()` likewise; a second registration of the same type is ignored.
3. `JobScheduleOptions.cs` (record: `Name`, `Enabled`, `IntervalSeconds`, `DailyAtUtc`, `TimeoutSeconds`, `RunAtStartup`, `DaysOfWeek`, `DayOfMonth`) and `JobScheduleReader.Read(IConfiguration, string jobName)`. A name with `:` (`ConnectorPollingJob:Skinport`) addresses the nested section. Defaults: `Enabled` true, `TimeoutSeconds` 600, `RunAtStartup` false. `StartupDelaySeconds` is accepted and ignored (architecture section 4.1). `JobConfigurationException` naming job and key when: the section is missing; neither or both of `IntervalSeconds` and `DailyAtUtc`; `IntervalSeconds` below 1; `DailyAtUtc` not `HH:mm`; `TimeoutSeconds` below 1; `DaysOfWeek` or `DayOfMonth` without `DailyAtUtc` or together; a day name that is not English; `DayOfMonth` outside 1 to 28. For `ConnectorPollingJob:<Connector>` with no interval, use `Connectors:<Connector>:PollingIntervalSeconds`.
4. `JobProgressSnapshot.cs` (record: `HasPendingWork`, `LastStepFinishedAtUtc`, `LastCompletedRunStartedAtUtc`, `FirstSeenAtUtc`; the runner fills it from the `job_state` row, FND-016) and `JobScheduleReader.GetDueSinceUtc(JobScheduleOptions schedule, JobProgressSnapshot progress, DateTime nowUtc)`, a pure function that returns the time from which the job is due, or null when it is not due, by the rules of architecture section 4.1 step 5: a disabled job is never due; pending work is due since `LastStepFinishedAtUtc`; an interval job with no completed run is due since `FirstSeenAtUtc`, otherwise since `LastCompletedRunStartedAtUtc` plus the interval (missed intervals are never replayed); a daily job is due since its latest scheduled time at or before now (respecting `DaysOfWeek` and `DayOfMonth`) when that time is later than `LastCompletedRunStartedAtUtc`, or, when it never completed, later than `FirstSeenAtUtc`; `RunAtStartup` makes a job that never completed due since `FirstSeenAtUtc`.
5. Tests: every rule of steps 1, 3 and 4 with in-memory configuration and fixed times, including a `Monday` job asked on a Tuesday, a `DayOfMonth` 1 job across a year end, a daily job seen for the first time after its time today (not due until tomorrow), an interval job whose last completed run is three intervals ago (due once, not three times), pending work of a disabled job (not due), a `StartupDelaySeconds` key (accepted) and double registration.

**Acceptance.**
- [ ] A missing `Jobs:<Name>` section throws `JobConfigurationException` containing the job name.
- [ ] `IBackgroundJob` has exactly one method, `RunStepAsync`, and the types equal architecture section 2.3.
- [ ] The build and test commands pass.

**Out of scope.** Running jobs, the `/jobs/run` endpoint and the `job_state` store (FND-016). Real jobs (workstream ING).

### FND-009 Database context, migrator, host commands and local database

- Phase: 0
- Size: L
- Model: senior
- Provides: contract:VirtualEconomyIndexDbContext, contract:DatabaseMigrator, contract:IPostMigrationStep, contract:IHostCommand
- Depends on: FND-005
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Context/`, `site/src/VirtualEconomyIndex.Data/Composition/Migration/`, `site/src/VirtualEconomyIndex.Data/Composition/Commands/`, `site/src/VirtualEconomyIndex.Data/Configuration/Data.Database.json`, `site/.config/dotnet-tools.json`, `infrastructure/compose.development.yaml`, `infrastructure/development.env.example`, `infrastructure/mysql/development/`, `site/tests/VirtualEconomyIndex.Data.Tests/Context/`, `site/tests/VirtualEconomyIndex.Data.Tests/Composition/Commands/`, `site/tests/VirtualEconomyIndex.Data.Tests/ProviderVerification/`
- Read first: `docs/06-architecture.md` sections 2.4, 8 (keys `ConnectionStrings:*`, `Database:*` and `Data:BulkInsertRowsPerStatement`) and 9.1; `docs/07-data-model.md` sections 0 and 6; `docs/01-decisions.md` TECH-3, TECH-9 and REPO-4; this file, "Conventions" and "Choices"

**Goal.** The empty context every later task fills through entity configurations, the migrator that runs at application start, a command contract for one-off runs, a local MySQL, and proof that the provider works on MySQL 8.4.

**Steps.**
1. `infrastructure/compose.development.yaml`: service `mysql`, image `mysql:8.4.<patch>` pinned, database and user `virtualeconomyindex`, port `127.0.0.1:3307:3306`, a named volume, `conf.d` with `local_infile=OFF` (like shared hosting, TECH-3), `default-time-zone='+00:00'`, `utf8mb4` and `utf8mb4_0900_ai_ci`, `ngram_token_size=2`; an initialise script granting the user `virtualeconomyindex\_%` databases. `development.env.example` with `development-only` passwords.
2. `Context/`: `SnakeCaseNamer`, `SnakeCaseNamingConvention` (explicit names win), `VirtualEconomyIndexDbContext` with **no `DbSet`**, `ApplyConfigurationsFromAssembly`, Unicode strings and `decimal(18,4)` by default; `DatabaseOptions` (`Database:CommandTimeoutSeconds` 30, `Database:MigrateAtStart` false in `Data.Database.json`); `DatabaseModule` registering the context with `UseMySQL` and a singleton `MySqlConnector.MySqlDataSource` from `ConnectionStrings:VirtualEconomyIndex`, failing at start when it is missing (no `AllowLoadLocalInfile` requirement: bulk writes are multi-row statements, TECH-3); `DesignTimeDbContextFactory`. Pin `dotnet-ef` in `site/.config/dotnet-tools.json`.
3. `Composition/Migration/`: `IPostMigrationStep` (`Order`, `ExecuteAsync`); `DatabaseMigrator.RunAsync(IServiceProvider, CancellationToken)` takes `GET_LOCK('<database>:migrations', 120)` on a dedicated connection, migrates, runs post-migration steps by `Order` then type name, releases the lock, returns the count applied; `MigrateDatabaseAtStartAsync(this WebApplication app)` runs it when `Database:MigrateAtStart` is true, logs `Critical` and rethrows on failure so the process exits.
4. `Composition/Commands/`: `IHostCommand` (`Name`, `ExecuteAsync(arguments, token)` returning an exit code); `HostCommandRunner.TryRunAsync(IHost, string[])` returns `null` unless `arguments[0]` is `--<Name>` of a registered command; duplicate names throw; `MigrateHostCommand` (`migrate`) and its module.
5. Tests: naming unit tests; a missing connection string fails with the expected message; command runner cases. Provider verification (integration, Testcontainers `mysql:8.4`): (a) migrate on an empty database and two concurrent `RunAsync` calls; (b) Identity stores with `long` keys; (c) `snake_case` columns and types in `information_schema`; (d) through `MySqlConnector`, one parameterised multi-row `INSERT ... ON DUPLICATE KEY UPDATE` of 1,000 rows, half of them existing keys, updates the existing rows and inserts the new ones, and a multi-row `INSERT IGNORE` with repeated keys skips them, both with `local_infile` off; (e) one connection string works for both drivers. Optional, by hand and not as a test: in a container started with `--local-infile=1` and `AllowLoadLocalInfile=true`, check `MySqlBulkCopy` with `ConflictOption.Ignore` and record the result as a fact for later (it may be used only if the simply.com database turns out to allow it, TECH-3).
6. By hand: `dotnet ef migrations add Probe --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Web` creates a migration; then remove it. **Commit no migration** (workstream DAT owns `Migrations/`).

**Acceptance.**
- [ ] `grep -c "DbSet<" site/src/VirtualEconomyIndex.Data/Context/VirtualEconomyIndexDbContext.cs` prints 0; no file under `Migrations/`.
- [ ] Tests (a) to (e) pass; the completion note has one "Verified facts" line per letter, the optional `MySqlBulkCopy` result, and the local MySQL settings read back with `SELECT @@local_infile, @@time_zone, @@collation_server`.
- [ ] The build and test commands pass.

**Out of scope.** Entities and migrations (workstream DAT). Calling the migrator from `Program.cs` (FND-012). `--run-job` (FND-016).

### FND-012 Web host, health, logging and placeholder home page

- Phase: 0
- Size: L
- Model: senior
- Provides: contract:HealthEndpoints
- Depends on: FND-009
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Program.cs`, `site/src/VirtualEconomyIndex.Web/VirtualEconomyIndex.Web.csproj`, `site/src/VirtualEconomyIndex.Web/appsettings.json`, `site/src/VirtualEconomyIndex.Web/appsettings.Development.json`, `site/src/VirtualEconomyIndex.Web/Properties/launchSettings.json`, `site/src/VirtualEconomyIndex.Web/Properties/PublishProfiles/`, `site/src/VirtualEconomyIndex.Web/Hosting/`, `site/src/VirtualEconomyIndex.Web/Features/PlaceholderHomePage/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.PlaceholderHomePage.json`, `site/src/VirtualEconomyIndex.Data/Composition/Hosting/`, `site/tests/VirtualEconomyIndex.Web.Tests/Hosting/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/PlaceholderHomePage/`, `site/tests/VirtualEconomyIndex.Data.Tests/Composition/Hosting/`
- Read first: `docs/06-architecture.md` sections 2.3, 3.1, 3.3, 3.7, 3.8 (forwarded headers and health), 9.1, 9.2 and 9.7 (logs and the `application_log` columns); `docs/01-decisions.md` MIN-2, HOST-1, HOST-2, HOST-5, HOST-7, TECH-2, TECH-4 and TECH-12; this file, "Conventions" and "Choices"

**Goal.** The one `Program.cs`, written once, and a Web project that publishes for the simply.com suite. The application migrates at start, answers `/health`, writes warnings and errors to the `application_log` table in Production and shows a placeholder home page, so workstream OPS can publish it the same day.

**Steps.**
1. `Data/Composition/Hosting/HostDefaults.cs`: `AddVirtualEconomyIndexHostDefaults(this IHostApplicationBuilder builder)`: `TimeProvider.System`; logging providers cleared, then in `Development` the simple console, and in every other environment the `application_log` provider of step 2 (no console: there is none to read on shared hosting); `Microsoft.AspNetCore` and `Microsoft.EntityFrameworkCore` at `Warning`; then `AddVirtualEconomyIndexModules()`. `Telemetry.cs` with `ActivitySource` and `Meter` named `VirtualEconomyIndex` (used by workstream ING; nothing exports them yet).
2. `Data/Composition/Hosting/ApplicationLogLoggerProvider.cs` and its options (`Logging:Database:MinimumLevel` `Warning`, `Logging:Database:QueueCapacity` 1000): entries at or above the level go into a bounded in-memory queue (when full, the oldest entry is dropped and a counter goes up); one consumer task, started with the provider and stopped on dispose, writes them with a short parameterised `INSERT` into `application_log` through `MySqlDataSource`, with the columns of architecture section 9.7 (`job_name`, `job_run_identifier` and `connector_name` from logging scopes of those names; `trace_identifier` from the current activity). The provider never logs to itself (its own category and `MySqlConnector` are excluded), never throws, and counts failed writes (for example while the table does not exist yet) instead. Dispose flushes the queue for at most 5 seconds. The counters are readable through a small `IApplicationLogStatistics` service for `/owner/status/` (workstream WEB).
3. `Hosting/WebHostServiceCollectionExtensions.cs` (`AddWebHostServices`): Razor Pages, lowercase URLs with trailing slash, localisation with the fixed culture `en-US` and no request culture providers, output cache (size limit from `Caching:OutputCacheSizeLimitMegabytes`, 64), rate limiter shell, authentication, authorisation, anti-forgery, `HybridCache`, problem details, data protection keys in `DataProtection:KeysDirectory` (relative paths resolve against the content root), forwarded headers (`X-Forwarded-For`, `X-Forwarded-Proto`, forward limit 1) trusted only from `ForwardedHeaders:KnownNetworks`. `Hosting/HostPipelineStartupFilter.cs`: forwarded headers, exception handler `/errors/500/`, status code pages `/errors/{0}/`.
4. `Hosting/HealthEndpoints.cs`: `MapVirtualEconomyIndexHealthEndpoints()` maps `GET /health`: 200 `{"status":"healthy"}` when the database answers within 2 seconds and no migration is pending, otherwise 503 `{"status":"unhealthy","reason":"<text>"}`; `Cache-Control: no-store`; no rate limiting, no output cache, anonymous. The publish workflow of workstream OPS polls it after every upload (HOST-5).
5. `Program.cs`: create builder; `AddServerHeader = false`; `AddWebHostServices`; `AddVirtualEconomyIndexHostDefaults`; build; log `ModuleCatalogue.Describe()`; `HostCommandRunner.TryRunAsync` (return its code when not null); `await app.MigrateDatabaseAtStartAsync()`; static files; routing; localisation; rate limiter; authentication; authorisation; anti-forgery; output cache; `MapRazorPages`; `MapVirtualEconomyIndexEndpoints`; `MapVirtualEconomyIndexHealthEndpoints`; run. End with `public partial class Program;`. Out-of-process hosting under IIS needs no code: `WebApplication.CreateBuilder` turns on IIS integration when the ASP.NET Core Module starts the process.
6. Web project file: `<AspNetCoreHostingModel>InProcess</AspNetCoreHostingModel>` (HOST-1); a property group conditioned on `'$(_IsPublishing)' == 'true'` with `RuntimeIdentifier` `win-x86` and `SelfContained` true (see "Choices"; verify the property name in the installed SDK); `App_Data/**` excluded from publish. `Properties/PublishProfiles/SimplyCom.pubxml` for the owner's manual publish from Visual Studio (HOST-5): `Release`, `win-x86`, self-contained, not single-file, not trimmed, FTP target left empty for the owner to fill in locally.
7. `appsettings.json`: `ForwardedHeaders:KnownNetworks` `127.0.0.0/8` and `::1/128` (the ASP.NET Core Module forwards from the loopback address, architecture section 3.8); `Database:MigrateAtStart` true; `AllowedHosts` `*`; `DataProtection:KeysDirectory` `App_Data/data-protection-keys`; `Caching:OutputCacheSizeLimitMegabytes` 64; `Logging:Database` defaults. `appsettings.Development.json`: the local connection string of architecture section 9.1; `Jobs:Enabled` false; `Owner:Key` `development-only`. `launchSettings.json`: `http://localhost:5080`.
8. `Features/PlaceholderHomePage/` (the pattern every feature copies, with a `README.md` of at most 30 lines): options (`PlaceholderHomePage:Enabled`, `Title`, `Message` in `Web.PlaceholderHomePage.json`), `PlaceholderHomePageServiceCollectionExtensions`, a module implementing `IFeatureModule` and `IEndpointModule` that maps `GET /` to a small static HTML document (title, message, `<meta name="robots" content="noindex">`, no script, no cookie) with route order 1000, so a Razor page at `/` wins.
9. Tests with `WebApplicationFactory<Program>`, `Database:MigrateAtStart` false and `Jobs:Enabled` false: `/health` is 503 with a closed database port, and 200 after migrating a Testcontainers MySQL (integration); no `Server` and no `Set-Cookie` header; `/` returns the placeholder with status 200; the `/` endpoint in `EndpointDataSource` has order 1000; the culture is `en-US` whatever `Accept-Language` says; a request from the loopback address with `X-Forwarded-For: 203.0.113.7` and `X-Forwarded-Proto: https` sees that address and `IsHttps` true. Logger provider (Data.Tests): an `Information` entry is not queued; a full queue drops the oldest and counts it; a write failure is counted and not thrown; dispose flushes; integration (Testcontainers, `application_log` created by hand from architecture section 9.7): a `Warning` with a `job_name` scope becomes one row with that column filled.

**Acceptance.**
- [ ] `dotnet run --project site/src/VirtualEconomyIndex.Web` with the local database migrates and `curl -i http://localhost:5080/health` answers 200; `/` shows the placeholder.
- [ ] On Linux, `dotnet publish site/src/VirtualEconomyIndex.Web -c Release -r win-x86 --self-contained -o /tmp/web-publish` succeeds; the output holds `VirtualEconomyIndex.Web.exe` and a `web.config` containing `hostingModel="outofprocess"`; and `dotnet build site/VirtualEconomyIndex.slnx` still builds without a runtime identifier.
- [ ] `Program.cs` holds no feature registration other than the calls of step 5.
- [ ] The build and test commands pass.

**Out of scope.** Security headers and rate limit policies (FND-014). Jobs and `/jobs/run` (FND-016). Layout and error pages (workstream DES). The publish workflow, the `www` rewrite rule and the secrets in `web.config` (workstream OPS). The `application_log` migration and its retention (workstreams DAT and ING). The Tailwind build hook in the same project file (FND-018).

### FND-014 Security headers and rate limiting

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:RateLimitingPolicyNames
- Depends on: FND-012
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/SecurityHeaders/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SecurityHeaders.json`, `site/src/VirtualEconomyIndex.Web/Features/RateLimiting/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.RateLimiting.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/SecurityHeaders/`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/RateLimiting/`
- Read first: `docs/06-architecture.md` sections 3.8 and 8 (keys `Security:*`, `RateLimiting:*`, `Advertising:Enabled`); `docs/01-decisions.md` HOST-1, HOST-2 and MIN-2; this file, "Conventions"

**Goal.** Every response carries the security headers of architecture section 3.8, and the named rate limiters exist with defaults in configuration, keyed on the visitor's address that IIS passes on through the ASP.NET Core Module.

**Steps.**
1. Security headers, built from `Security:*` options: `Strict-Transport-Security` (only over `https`), `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy`, and the content security policy of section 3.8 **without** the Cloudflare script and connect sources (HOST-2: no Cloudflare). Steam image hosts in `Security:ImageSources` (verify against one real item image URL). `Additional*Sources` are appended only when `Advertising:Enabled` is true. A startup filter adds the middleware; a module registers it.
2. `RateLimitingPolicyNames.cs`: `Pages`, `Search`, `SignIn`, `MagicLink`, `AccountWrite`, `InventoryLookup`, `NewsletterSignUp`, `ShareCard`. `Web.RateLimiting.json` holds every default of section 3.8; start fails when a name has no entry.
3. The global limiter applies `Pages` per client address (`HttpContext.Connection.RemoteIpAddress` after the forwarded headers middleware of FND-012, which trusts `X-Forwarded-For` only from the loopback address where the ASP.NET Core Module connects; no `CF-Connecting-IP`) to every request except `/health` and `/jobs/run` (the URL cron always comes from the same simply.com address; `/jobs/run` limits wrong keys with `SignIn` itself, FND-016). Named policies for the rest. Rejections: 429 with `Retry-After` and `Cache-Control: no-store`. `IRateLimitGate` (`TryAcquireAsync(limiterName, partitionKey, token)`) for limits keyed inside a handler (`MagicLink`, workstream ACC).
4. Tests: policy text with advertising off and on; headers present on `/health`, a 404 and `/`; the fourth request with `Pages` set to 3 is 429; `/health` and `/jobs/run` are never limited by `Pages`; two addresses forwarded from the loopback address have separate budgets; an `X-Forwarded-For` header from a non-loopback connection is ignored; the gate refuses the fourth `MagicLink` call within an hour.
5. Verify, if the site is already published when this task runs: the address the application sees for a request is the visitor's own and not a simply.com front server. Record it in the completion note. If the site is not published yet, write this check under "Follow-up needed" for workstream OPS; if the address is wrong, report which address range must be added to `ForwardedHeaders:KnownNetworks` (owned by FND-012).

**Acceptance.**
- [ ] `curl -sI http://localhost:5080/` shows the four fixed headers and `Content-Security-Policy`.
- [ ] Every limit and source list comes from configuration.
- [ ] The build and test commands pass.

**Out of scope.** Applying policies to real pages (WEB, ACC). API key limits (workstream API).

### FND-016 Job runner and `/jobs/run` endpoint

- Phase: 0
- Size: L
- Model: senior
- Provides: contract:IJobRunRecorder, contract:JobScheduler
- Depends on: FND-006, FND-012, FND-014
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Scheduling/Running/`, `site/src/VirtualEconomyIndex.Worker/Scheduling/Hosting/`, `site/src/VirtualEconomyIndex.Worker/Configuration/Worker.Scheduling.json`, `site/src/VirtualEconomyIndex.Data/Composition/Jobs/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Running/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Hosting/`
- Read first: `docs/06-architecture.md` sections 2.3 (background job), 4.1 (the whole section, including the `job_state` columns) and 8 (keys `Jobs:*` and `Owner:Key`); `docs/07-data-model.md` section 2.6 (table `job_runs`); `docs/01-decisions.md` TECH-4, HOST-1, HOST-7 and MIN-2; this file, "Conventions" and "Choices" (row "Tables the job runner and logger use": `job_runs` is created by the migration of DAT-012 and `job_state` by workstream DAT once the data model has it; this task depends on neither, because DAT starts after `milestone:skeleton`, so it creates both tables by hand in its tests and reports a missing table clearly at run time)

**Goal.** Jobs run in bounded steps when `GET /jobs/run?key=<Owner:Key>` is called (the simply.com URL cron, every 5 minutes). One call takes a MySQL lock, runs the due jobs step by step until `Jobs:StepBudgetSeconds` is used, saves each job's progress in `job_state`, records each step in `job_runs`, and answers with a text summary. A recycle in the middle of a step loses only that step. `--run-job <Name>` runs one job locally. There is no `BackgroundService` and no `PeriodicTimer` (TECH-4).

**Steps.**
1. `Data/Composition/Jobs/` (in Data so that any module, including Data's own, can implement it): `IJobStepCompletedHandler` (`Task OnStepCompletedAsync(JobStepCompletion completion, CancellationToken cancellationToken)`) and the record `JobStepCompletion(string? JobName, string? Status, DateTime CompletedAtUtc)`; `JobName` and `Status` are null for the call that ends a `/jobs/run` call. XML comment: "Register implementations from the feature's own module. Never add to a central list."
2. `Running/`: `JobRunStatusNames` (`Running`, `Succeeded`, `Failed`, `Skipped`); `JobRunnerOptions` (`Jobs:Enabled`, `StepBudgetSeconds` 45, `MinimumStepSeconds` 10, `AbandonedStepGraceSeconds` 120, `CallIntervalSeconds` 300; validated, `MinimumStepSeconds` below `StepBudgetSeconds`); `IJobRunRecorder` (`StartAsync`, `CompleteAsync`, `RecordSkippedAsync`, `MarkAbandonedAsync(DateTime startedBeforeUtc)`) and `MySqlJobRunRecorder` on the columns of data model section 2.6; `IJobStateStore` (`GetAllAsync`, `EnsureAsync(jobName)` which inserts a row with `created_at_utc` when absent, `SaveSuccessfulStepAsync`, `SaveFailedStepAsync`, `SaveEndpointCallAsync`) and `MySqlJobStateStore` on the `job_state` columns of architecture section 4.1. Both use parameterised SQL through `MySqlDataSource` and no entity class. `IJobRunLock` and `MySqlJobRunLock`: `GET_LOCK('<database>:jobs:run', 0)` on a dedicated connection that stays open for the whole call (hashed when over 64 characters); disposing releases the lock and closes the connection.
3. `Running/JobRunner.cs`: `RunCallAsync(string? onlyJobName, CancellationToken)` returns a `JobRunCallReport` and follows architecture section 4.1 steps 3 to 7 exactly: lock (held: report `another call is running`); mark abandoned steps; build `JobProgressSnapshot`s from `job_state` and ask `JobScheduler` for the due jobs in order; while due jobs remain and at least `MinimumStepSeconds` of the budget is left, run one step per job in a new scope with `DeadlineUtc` = the earlier of the budget end and now plus the job's `TimeoutSeconds`, and a token cancelled 5 seconds after `DeadlineUtc` or at application stop; record success (saved state, pending work, counts, completed-run times) or failure (saved state unchanged, consecutive failures up, `Error`, and `Critical` from the third failure in a row); a job that returned `Continue` goes to the back of the queue; a failed job is not retried in the same call; call every `IJobStepCompletedHandler` after each step and once at the end of the call (a handler exception is logged at `Warning`); save the `JobRunEndpoint` row; release the lock. `RunSingleJobAsync(string jobName, CancellationToken)` for `--run-job`: same lock, ignores the schedule and `Jobs:Enabled`, runs steps of that job until it completes or a step fails. Logging scopes `job_name` and `job_run_identifier` around each step. When `job_runs` or `job_state` does not exist, the call ends with a clear error naming the table (logged at `Error`), not with a generic exception. Metrics `virtualeconomyindex.job.duration` and `virtualeconomyindex.job.runs` on `Telemetry.Meter`.
4. `Hosting/`: `JobRegistry` (all `IBackgroundJob` services plus every `IBackgroundJobSource`; duplicate names throw); `JobScheduler` (not a hosted service): reads every schedule with `JobScheduleReader`, and `GetDueJobs(snapshots, nowUtc)` returns the due jobs ordered by due time, then name; `JobScheduleValidationStartupFilter` (an `IStartupFilter`) reads every schedule when the application starts, so a job without configuration stops the application at start with its name; `JobRunEndpointModule` (`IEndpointModule`) maps `GET /jobs/run`: compares `key` with `Owner:Key` in constant time (`CryptographicOperations.FixedTimeEquals` on SHA-256 hashes); no key configured or a wrong key answers 404; the endpoint carries the named rate limit policy `SignIn` of FND-014 (`RequireRateLimiting("SignIn")`; Worker cannot reference Web's `RateLimitingPolicyNames`, so the name is read from `Jobs:RateLimitPolicyName`, default `SignIn`), which allows the URL cron's 3 calls in 15 minutes and stops key guessing; `Jobs:Enabled` false answers 503 `jobs are switched off`; the optional `job` parameter names one job (unknown name: 404); success answers 200 `text/plain` with one line per step and a last line with budget used and jobs still due; every answer carries `Cache-Control: no-store` and `X-Robots-Tag: noindex`, and the endpoint is excluded from the output cache; `RunJobHostCommand` (`run-job`): exit 0 completed, 1 failed, 2 skipped because the lock is held, 3 unknown or missing name (listing the known names); `SchedulingModule` registers all of these, always.
5. `Worker.Scheduling.json`: `Jobs:Enabled` true, `StepBudgetSeconds` 45, `MinimumStepSeconds` 10, `AbandonedStepGraceSeconds` 120, `CallIntervalSeconds` 300, `RateLimitPolicyName` `SignIn`.
6. Tests with fakes and `FakeTimeProvider`: a step that completes; a step that returns `Continue` saves its state, runs again in the same call when budget is left, and receives that state; no step starts with less than `MinimumStepSeconds` left; `DeadlineUtc` is cut to the budget; a step that overruns its deadline by 5 seconds is cancelled and recorded `Failed`; a failure keeps the saved state, is not retried in the same call, and logs `Critical` on the third failure in a row; due order (pending work and oldest due first); the `job` parameter runs a job that is not due; handlers are called after success, after failure and once at the end of a call with no step, and a throwing handler changes nothing; wrong key, missing key and no configured key answer 404; the eleventh call within 15 minutes is answered 429 by the `SignIn` policy; `Jobs:Enabled` false answers 503 and runs nothing; a missing section stops start; the four exit codes. Integration (Testcontainers; `job_runs` and `job_state` created by hand from data model section 2.6 and architecture section 4.1): recorder and state rows after a completed and a continued run; two concurrent calls, the second answering `another call is running`; closing the lock connection frees the lock (the recycle case); a `Running` row older than the budget plus the grace is marked abandoned and its job's step is repeated with the old saved state; a second database on the same server is not blocked by the lock; a missing `job_state` table gives the clear error.

**Acceptance.**
- [ ] `dotnet run --project site/src/VirtualEconomyIndex.Web -- --run-job NoSuchJob` exits 3 and lists the known names.
- [ ] With `Jobs__Enabled=true` and the local database, `curl -i "http://localhost:5080/jobs/run?key=development-only"` answers 200 `text/plain` and `curl -i "http://localhost:5080/jobs/run?key=wrong"` answers 404.
- [ ] `grep -rn "BackgroundService\|PeriodicTimer\|IHostedService" site/src/VirtualEconomyIndex.Worker/Scheduling` prints nothing.
- [ ] The build and test commands pass.

**Out of scope.** Real jobs (ING, ACC, GRO). The `JobRun` and `JobState` entities and their migrations (DAT). Pruning `job_runs` (ING). The cache invalidation handler (FND-026). The `/owner/status/` page that shows `job_state` (WEB). Setting up the URL cron in the simply.com control panel (owner, workstream OWN).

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
1. In `CLAUDE.md`, replace only the "Commands" section (keep every rule): restore, build, format check, unit and integration tests, end-to-end tests with the browser install command, owned-path check, local database start and reset (Docker is for local development and tests only, TECH-9), `dotnet run --project site/src/VirtualEconomyIndex.Web`, `-- --migrate`, `-- --run-job <Name>`, and one call of the job runner exactly as the URL cron makes it (start the application with `Jobs__Enabled=true`, then `curl "http://localhost:5080/jobs/run?key=development-only"`), as in architecture section 9.1. The publish check `dotnet publish site/src/VirtualEconomyIndex.Web -c Release -r win-x86 --self-contained -o <folder>`. No `docker exec`, `docker compose` for the site, SSH or server command: production is published by workstream OPS's workflow. Name the pattern folder `site/src/VirtualEconomyIndex.Web/Features/PlaceholderHomePage/`.
2. `site/README.md` (at most 60 lines): local development from architecture section 9.1, corrected to the one-application shape; a table of the projects with one line each; which commands do not exist yet and which workstream adds them (`--seed-sample-data`, DAT).
3. Run every command of both files from a clean clone and record exit code and duration. Check and tick: fifteen projects and the architecture test; each contract of this file exists at the path its task names; a probe fragment `Configuration/Worker.Probe.json` is loaded; a probe job registered with `AddBackgroundJob` that needs three steps (it returns `Continue` twice) completes over local calls of `/jobs/run`, writing three `job_runs` rows and leaving its `job_state` row with no pending work, and `--run-job` runs it to completion in one command (tables created by hand from data model section 2.6 and architecture section 4.1); without its section the application stops at start naming it (then delete probes); `grep -rn "BackgroundService\|PeriodicTimer" site/src` prints nothing; the `win-x86` self-contained publish succeeds and its `web.config` says `hostingModel="outofprocess"`; `BuildTailwindStyleSheet` is skipped without `Styles/site.css`; the workflow is green on the latest merged pull request.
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
- Read first: `docs/06-architecture.md` sections 3.2, 3.3, 3.4 and 4.1 (the step-completed hook); `docs/07-data-model.md` section 2.6 (table `cache_invalidation_events`); `docs/01-decisions.md` TECH-4, MIN-2 and HOST-2; this file, "Conventions"

**Goal.** Cached pages and queries are evicted at the end of the job step that wrote a cache invalidation event. Jobs and pages run in the same process (MIN-2), and there is no hosted service or timer on shared hosting (TECH-4), so the listener is an `IJobStepCompletedHandler` (FND-016) that the job runner calls after every step and at the end of every `/jobs/run` call.

**Steps.**
1. `CacheInvalidationOptions.cs` (section `CacheInvalidation`): `Enabled` (true), `MaximumEventsPerCall` (2000, range 1 to 100000) in `Data.CacheInvalidation.json`.
2. `ICacheInvalidationEventReader` and `CacheInvalidationEventReader` (scoped): newest identifier, and events after an identifier ordered by `identifier`, at most a given count, with parameterised SQL through the context.
3. `CacheInvalidationListener.cs` (singleton, implements `IJobStepCompletedHandler`; no `BackgroundService`, no `PeriodicTimer`): keeps the last seen identifier in memory; on its first call after a start it sets it to the newest identifier and evicts nothing (the caches are empty after a start or recycle); on every later call it reads events after the last seen identifier, in pages of `MaximumEventsPerCall` until none are left, and per distinct tag calls `HybridCache.RemoveByTagAsync` and, when registered, `IOutputCacheStore.EvictByTagAsync`, then moves the last seen identifier forward. Calls never overlap, because the job runner calls handlers one at a time under its lock; guard with a `SemaphoreSlim` anyway. A failure is logged at `Warning` and never thrown, with one `Error` after 5 failures in a row; the last seen identifier does not move on failure, so the next call retries.
4. `CacheInvalidationServiceCollectionExtensions.cs` and `CacheInvalidationModule.cs`: bind options, register the reader, register the listener as an `IJobStepCompletedHandler` only when enabled.
5. Tests: events before the first call are ignored; two events with one tag evict once; a cached `HybridCache` entry is recomputed after its tag's event; more events than `MaximumEventsPerCall` are all handled in one call; a failing reader does not throw and the events are handled at the next call; disabled means no handler registered. One integration test reads an inserted row.

**Acceptance.**
- [ ] With the application running locally and `Jobs__Enabled=true`, an inserted event with tag `content` evicts a page cached with that tag at the next local call of `/jobs/run` (once workstream SEO's output cache policies exist; until then the unit tests are the proof and the completion note says so).
- [ ] `grep -rn "BackgroundService\|PeriodicTimer" site/src/VirtualEconomyIndex.Data/Composition/CacheInvalidation` prints nothing.
- [ ] The build and test commands pass.

**Out of scope.** Writing events (`contract:ICacheInvalidationEventWriter`, ING). Deleting old events (`DataRetentionJob`, ING). The step-completed hook itself (FND-016).
