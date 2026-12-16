# FND: Foundation

## Purpose

This workstream builds the skeleton that makes parallel work possible: repository hygiene files, the `site/` solution with every project of decisions section 4, central package management, the composition contracts of `docs/06-architecture.md` section 2.3 (so that no later task edits `Program.cs`, a central list or a shared configuration file, decision REPO-3), the three hosts (Web, Api, Worker), the job scheduler, the empty database context with its migrator, the local development database, the Tailwind build hook, the continuous integration workflow with the owned-path check, and `CLAUDE.md`.

FND-001 to FND-025 are a **strictly ordered chain**. Each task depends on the one before it. One senior agent runs the chain alone, one pull request per task, before any other workstream starts. FND-025 provides `milestone:skeleton`. FND-026 is the only task after the milestone; it waits for a table of workstream DAT.

## Owned paths

- Repository root files: `.gitignore`, `.gitattributes`, `README.md`, `CLAUDE.md`, `content/.gitkeep`, `extension/.gitkeep`, `docs/tasks/done/.gitkeep`
- `.github/` except the deploy workflows of workstream OPS: `.github/workflows/site-pull-request.yaml`, `.github/scripts/`, `.github/pull_request_template.md`, `.github/dependabot.yml`, `.github/gitleaks.toml`
- Build configuration: `site/global.json`, `site/nuget.config`, `site/.editorconfig`, `site/Directory.Build.props`, `site/Directory.Build.targets`, `site/Directory.Packages.props`, `site/VirtualEconomyIndex.slnx`, `site/README.md`, every project file (`*.csproj`) at the moment it is created
- `site/src/VirtualEconomyIndex.Data/Composition/` and `site/src/VirtualEconomyIndex.Data/Context/` (the context has no `DbSet` properties and is never edited again)
- `site/src/VirtualEconomyIndex.Worker/Scheduling/`, `site/src/VirtualEconomyIndex.Worker/Program.cs`, `site/src/VirtualEconomyIndex.Worker/appsettings*.json`
- `site/src/VirtualEconomyIndex.Web/Program.cs`, `appsettings*.json`, `Properties/`, `Hosting/`, `Features/SecurityHeaders/`, `Features/RateLimiting/`, `Features/BuildInformation/`, and the two contract folders `Seo/Sitemaps/` (three contract files only) and `Components/Navigation/` (three contract files only)
- `site/src/VirtualEconomyIndex.Api/Program.cs`, `appsettings*.json`, `Properties/`, `Hosting/`
- The matching test folders named in each task, `site/tests/VirtualEconomyIndex.EndToEnd/Shared/`
- In `infrastructure/` (otherwise owned by workstream OPS): `infrastructure/compose.development.yaml`, `infrastructure/development.env.example`, `infrastructure/mysql/development/`

After `milestone:skeleton`, a project file, `Directory.Packages.props` and `site/Directory.Build.targets` may be edited by a task of another workstream that lists the file in its owned paths (and holds the `packages` lock for `Directory.Packages.props`).

## Conventions for every FND task

1. **Names.** One public type per file, file name equals type name (architecture section 2.2). No abbreviated identifiers (TECH-14). Namespaces equal the project name plus the folder path.
2. **Commands before every pull request** (from FND-003 on): `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`.
3. **Tests.** xUnit version 2 (`xunit` 2.9 line). Unit tests need no database and no network. Tests that start a container carry `[Trait("Category", "Integration")]`; Playwright tests carry `[Trait("Category", "EndToEnd")]`. Time comes from `TimeProvider`; tests use `FakeTimeProvider`.
4. **Configuration.** Nothing is a constant in code that TECH-13 calls configuration. Options classes are bound with `ValidateDataAnnotations().ValidateOnStart()`. Host-level keys go in the host's `appsettings.json`; feature keys go in a fragment `Configuration/<ProjectShortName>.<FeatureName>.json` (architecture section 8). Project short names are `Data`, `Ingestion`, `Notifications`, `Worker`, `Web`, `Api`.
5. **Package versions.** A step that says "newest stable" means the newest stable version on nuget.org on the day that supports `net10.0`; the chosen version is written in the completion note. Never use a preview version.
6. **Verify items.** A step marked "Verify" is confirmed on the primary source and the result is written in the "Verified facts" line of the completion note `docs/tasks/done/<TASK-ID>.md`.
7. **Stop rule.** If a step cannot be done as written (a package has no .NET 10 release, an interface cannot be implemented as specified), stop, change nothing outside the owned paths, and report in the completion note under "Follow-up needed". Do not redesign.

## Choices made where the specification is silent or disagrees

| Topic | Documents | Choice used in this file |
|---|---|---|
| Number of composition contracts | Architecture section 2.3 says "four contracts" and then defines five interfaces plus `IBackgroundJobSource` | All of them are created (FND-005 to FND-007) |
| MySQL lock names | Architecture sections 4.1 and 9.4 name the locks `job:<Name>` and `virtualeconomyindex-migrations`; section 9.2 puts staging on the same MySQL server, where named locks are server-wide | Lock names start with the database name (FND-009, FND-016), so staging never blocks production |
| Log field names | Architecture section 9.7 names `AddJsonConsole` and lower-case field names that this formatter does not produce | A custom one-line JSON formatter writes exactly the listed fields (FND-010) |
| Running one command in a host | Architecture section 9.1 lists `--migrate`, `--seed-sample-data` and `--run-job`; no document says how a later workstream adds one without editing `Program.cs` | `IHostCommand` (FND-011) |
| First run of a daily job | `docs/tasks/ING-ingestion-and-calculation.md` rule 3 says every job runs once after `StartupDelaySeconds`; architecture section 4.2 lists "at start" only for some jobs | Interval jobs run after the startup delay; daily jobs run at their time, and at start only with `Jobs:<Name>:RunAtStartup` true (FND-006) |
| Lock files | Architecture section 11 asks for lock files; a changed package reference changes `packages.lock.json` in projects outside a task's owned paths | Lock files are on; the owned-path check always allows `packages.lock.json` (FND-021) |
| Where the sitemap and navigation contracts live | Architecture section 2.3 places them in folders owned by workstreams SEO and DES | FND-007 creates only the contract files there; those workstreams own the rest of the folders |
| `CacheInvalidationListener` | Architecture section 3.4 defines it; no workstream claims it | FND-026, after the milestone |

## Task list

| Task | Title | Phase | Provides |
|---|---|---|---|
| FND-001 | Repository hygiene files and root layout | 0 | none |
| FND-002 | Build configuration and central package versions | 0 | none |
| FND-003 | Solution, projects and allowed references | 0 | none |
| FND-004 | Architecture test for forbidden references | 0 | none |
| FND-005 | Feature module contracts, module discovery and configuration fragments | 0 | `contract:IFeatureModule`, `contract:IEndpointModule`, `contract:ModuleDiscovery` |
| FND-006 | Background job contracts and schedule options | 0 | `contract:IBackgroundJob`, `contract:IBackgroundJobSource`, `contract:AddBackgroundJob` |
| FND-007 | Sitemap section and navigation entry contracts | 0 | `contract:ISitemapSectionProvider`, `contract:INavigationEntryProvider` |
| FND-008 | Local development database with Docker Compose | 0 | none |
| FND-009 | Database context, migrator and provider verification | 0 | `contract:VirtualEconomyIndexDbContext`, `contract:DatabaseMigrator`, `contract:IPostMigrationStep` |
| FND-010 | Host defaults: logging, Sentry, OpenTelemetry, time | 0 | `contract:HostDefaults` |
| FND-011 | Health endpoints and host commands | 0 | `contract:IHostCommand`, `contract:HealthEndpoints` |
| FND-012 | Web host | 0 | none |
| FND-013 | Security headers | 0 | none |
| FND-014 | Rate limiting policies and client address | 0 | `contract:RateLimitingPolicyNames` |
| FND-015 | Api host | 0 | none |
| FND-016 | Job runner: lock, run record, timeout, failure handling | 0 | `contract:IJobRunRecorder` |
| FND-017 | Job scheduler and Worker host | 0 | `contract:JobScheduler` |
| FND-018 | Tailwind standalone build hook | 0 | none |
| FND-019 | Sample feature module: build information | 0 | `contract:BuildInformation` |
| FND-020 | End-to-end test harness | 0 | `contract:SiteFixture` |
| FND-021 | Owned-path check script | 0 | none |
| FND-022 | Pull request template, Dependabot and secret scan configuration | 0 | none |
| FND-023 | Pull request workflow | 0 | none |
| FND-024 | `CLAUDE.md` and local command reference | 0 | none |
| FND-025 | Skeleton verification | 0 | `milestone:skeleton` |
| FND-026 | Cache invalidation listener | 1 | `contract:CacheInvalidationListener` |

## Tasks

### FND-001 Repository hygiene files and root layout

- Phase: 0
- Size: S
- Model: senior
- Provides: none
- Depends on: owner:github-settings
- Locks: none
- Owned paths: `.gitignore`, `.gitattributes`, `README.md`, `site/.editorconfig`, `content/.gitkeep`, `extension/.gitkeep`, `docs/tasks/done/.gitkeep`
- Read first: `docs/01-decisions.md` sections 2 and 4; `docs/06-architecture.md` sections 2.2 and 11

**Goal.** The repository has the root layout of decisions section 4 and the files that keep line endings, formatting and ignored files identical for every agent.

**Steps.**
1. Create `.gitignore` with these entries: `bin/`, `obj/`, `.vs/`, `.idea/`, `*.user`, `TestResults/`, `artifacts/`, `site/.tools/`, `node_modules/`, `.env`, `*.env`, `!*.env.example`, `infrastructure/development.env`, `playwright-report/`, `.DS_Store`. Do not ignore `packages.lock.json`.
2. Create `.gitattributes`: `* text=auto eol=lf`; `*.sh text eol=lf`; `*.png binary`; `*.woff2 binary`; `*.ico binary`; `*.resx text eol=lf`; `packages.lock.json linguist-generated=true`.
3. Create `site/.editorconfig` (`root = true`): UTF-8, `end_of_line = lf`, `insert_final_newline = true`, `trim_trailing_whitespace = true`; indent 4 spaces for `*.cs`, `*.cshtml`; 2 spaces for `*.json`, `*.yaml`, `*.yml`, `*.csproj`, `*.props`, `*.targets`, `*.slnx`, `*.css`, `*.js`. For `*.cs`: `csharp_style_namespace_declarations = file_scoped:error`; `dotnet_sort_system_directives_first = true`; `csharp_using_directive_placement = outside_namespace:error`; `dotnet_style_require_accessibility_modifiers = always:error`; `csharp_style_var_for_built_in_types = false:suggestion`; `dotnet_diagnostic.IDE0005.severity = error` (unused using); `dotnet_diagnostic.CA2100.severity = error` (SQL built from strings, architecture section 11); `dotnet_diagnostic.EF1002.severity = error` and `dotnet_diagnostic.EF1003.severity = error` (interpolated or concatenated raw SQL); `dotnet_diagnostic.CA1707.severity = none` only under `[site/tests/**.cs]` (test method names may contain underscores); `dotnet_diagnostic.CA1848.severity = none` and `dotnet_diagnostic.CA1873.severity = none` (logger message templates are written directly).
4. Create the empty files `content/.gitkeep`, `extension/.gitkeep` and `docs/tasks/done/.gitkeep`. Do not create or touch `arbitrage/` (REPO-1) and do not create `infrastructure/` here (FND-008 and workstream OPS do).
5. Replace `README.md` with an owner-facing entry of at most 40 lines: one paragraph from decision POS-1; a table of the top-level folders copied from decisions section 4; links to `CLAUDE.md`, `docs/01-decisions.md`, `docs/tasks/README.md` and `site/README.md` (the last one is created by FND-024; link it anyway).

**Acceptance.**
- [ ] `git check-attr eol -- site/.editorconfig` prints `eol: lf`.
- [ ] `git status --ignored` after `mkdir -p site/src/x/bin && touch site/src/x/bin/a` lists the file as ignored (then delete the probe).
- [ ] The folders `content/`, `extension/` and `docs/tasks/done/` exist on the branch; `arbitrage/` is untouched.
- [ ] `docs/tasks/done/FND-001.md` exists in the format of `docs/tasks/README.md`.

**Out of scope.** `site/` build files (FND-002). `CLAUDE.md` (FND-024). `.github/` (FND-021 to FND-023). `.dockerignore` (workstream OPS).

### FND-002 Build configuration and central package versions

- Phase: 0
- Size: M
- Model: senior
- Provides: none
- Depends on: FND-001
- Locks: packages
- Owned paths: `site/global.json`, `site/nuget.config`, `site/Directory.Build.props`, `site/Directory.Build.targets`, `site/Directory.Packages.props`
- Read first: `docs/01-decisions.md` TECH-1, TECH-3, TECH-4, TECH-8, REPO-5; `docs/06-architecture.md` sections 2.3, 2.4, 6 (OpenAPI line), 7 (sign-in packages), 9.7, 11 (supply chain row) and 12; this file, "Conventions for every FND task"

**Goal.** One place sets the compiler rules for every project and one file pins the version of every package the plan is known to need, so that later tasks rarely need the `packages` lock.

**Steps.**
1. `site/global.json`: `{ "sdk": { "version": "<newest 10.0 SDK>", "rollForward": "latestFeature" } }`.
2. `site/nuget.config`: `<clear />` then the single source `https://api.nuget.org/v3/index.json`.
3. `site/Directory.Build.props`, one `PropertyGroup`: `TargetFramework` `net10.0`; `LangVersion` `latest`; `Nullable` `enable`; `ImplicitUsings` `enable`; `TreatWarningsAsErrors` `true`; `AnalysisLevel` `latest-recommended`; `EnforceCodeStyleInBuild` `true`; `InvariantGlobalization` `false`; `RestorePackagesWithLockFile` `true`; `Deterministic` `true`; `ContinuousIntegrationBuild` `true` when `$(CI)` is `true`; `RestoreLockedMode` `true` when `$(CI)` is `true`; `NuGetAudit` `true` with `NuGetAuditMode` `direct`; `TailwindVersion` (the newest stable Tailwind CSS 4 release tag without the leading `v`; used by FND-018). A second `PropertyGroup` with `Condition="$(MSBuildProjectName.EndsWith('.Tests')) Or '$(MSBuildProjectName)' == 'VirtualEconomyIndex.EndToEnd'"`: `IsPackable` `false`, `IsTestProject` `true`.
4. `site/Directory.Build.targets`: one `ItemGroup` that makes every configuration fragment reach the output folder of the project and of every project that references it: `<Content Update="Configuration/*.json" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />` and `<None Update="Configuration/*.json" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />`. FND-005 proves this with a test.
5. `site/Directory.Packages.props`: `ManagePackageVersionsCentrally` `true`, `CentralPackageTransitivePinningEnabled` `true`, and one `PackageVersion` line, sorted by name, for each package below (newest stable; all `Microsoft.EntityFrameworkCore*`, `Microsoft.Extensions.*` and `Microsoft.AspNetCore.*` packages on the same 10.0 patch where that patch exists):

   | Group | Packages |
   |---|---|
   | Database | `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Relational`, `Microsoft.EntityFrameworkCore.Design`, `MySql.EntityFrameworkCore` (10.x; architecture section 2.4 names 10.0.12), `MySqlConnector`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore` |
   | Hosting and composition | `Microsoft.Extensions.Hosting`, `Microsoft.Extensions.DependencyModel`, `Microsoft.Extensions.Http.Resilience`, `System.Threading.RateLimiting`, `Microsoft.Extensions.Caching.Hybrid` |
   | Web and API | `Microsoft.AspNetCore.OpenApi`, `Microsoft.AspNetCore.Authentication.Google`, `AspNet.Security.OpenId.Steam` |
   | Content | `Markdig` (Markdown parser), `YamlDotNet` (front matter), `HtmlSanitizer` (sanitised Markdown, architecture section 11) |
   | Monitoring | `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.Http`, `OpenTelemetry.Instrumentation.Runtime`, `Sentry.Extensions.Logging`, `Sentry.AspNetCore` |
   | Ingestion | `NSec.Cryptography` |
   | Tests | `Microsoft.NET.Test.Sdk`, `xunit` (2.9 line), `xunit.runner.visualstudio`, `Microsoft.AspNetCore.Mvc.Testing`, `Microsoft.Extensions.TimeProvider.Testing`, `Testcontainers.MySql`, `Microsoft.Playwright`, `Deque.AxeCore.Playwright`, `AngleSharp`, `SkiaSharp`, `SkiaSharp.NativeAssets.Linux.NoDependencies` |

6. Verify (TECH-3, "re-verify in the first foundation task") on nuget.org: (a) `MySql.EntityFrameworkCore` has a stable 10.x version that depends on Entity Framework Core 10; (b) whether `Pomelo.EntityFrameworkCore.MySql` now has a stable version for Entity Framework Core 10. The provider stays `MySql.EntityFrameworkCore` whatever (b) shows; record both findings. If (a) is false, apply the stop rule: a provider change is a change to decision TECH-3.
7. Verify that `AspNet.Security.OpenId.Steam` has a release that supports .NET 10 (architecture section 7). If it has none, leave the package out and write that in "Follow-up needed" for workstream ACC.
8. Add an XML comment at the top of `Directory.Packages.props`: "Editing this file needs the `packages` lock (decision REPO-5). Add a version only when absent; never change an existing version in a feature task."

**Acceptance.**
- [ ] All five files exist and are well-formed (`dotnet msbuild site/Directory.Build.props -preprocess` exits 0 for the two MSBuild files).
- [ ] Every package of the table appears exactly once in `Directory.Packages.props`, or is named in the completion note with the reason it was left out.
- [ ] The completion note lists the chosen SDK version, the Tailwind version, every package version, and the results of steps 6 and 7.

**Out of scope.** Project files and the solution (FND-003). The Tailwind download target (FND-018). Technical verification of the provider against a running MySQL (FND-009).

### FND-003 Solution, projects and allowed references

- Phase: 0
- Size: M
- Model: senior
- Provides: none
- Depends on: FND-002
- Locks: packages
- Owned paths: `site/VirtualEconomyIndex.slnx`, `site/src/VirtualEconomyIndex.Domain/VirtualEconomyIndex.Domain.csproj`, `site/src/VirtualEconomyIndex.Data/VirtualEconomyIndex.Data.csproj`, `site/src/VirtualEconomyIndex.Ingestion/VirtualEconomyIndex.Ingestion.csproj`, `site/src/VirtualEconomyIndex.Notifications/VirtualEconomyIndex.Notifications.csproj`, `site/src/VirtualEconomyIndex.Worker/VirtualEconomyIndex.Worker.csproj`, `site/src/VirtualEconomyIndex.Web/VirtualEconomyIndex.Web.csproj`, `site/src/VirtualEconomyIndex.Api/VirtualEconomyIndex.Api.csproj`, `site/src/*/AssemblyMarker.cs`, `site/src/*/packages.lock.json`, `site/src/VirtualEconomyIndex.Web/Program.cs`, `site/src/VirtualEconomyIndex.Api/Program.cs`, `site/src/VirtualEconomyIndex.Worker/Program.cs`, `site/tests/*/*.csproj`, `site/tests/*/packages.lock.json`, `site/tests/*/SkeletonTests.cs`
- Read first: `docs/01-decisions.md` section 4 and TECH-1; `docs/06-architecture.md` sections 2.1 and 2.2; this file, "Conventions for every FND task"

**Goal.** `site/VirtualEconomyIndex.slnx` holds every source and test project of decisions section 4, with exactly the references that architecture section 2.1 allows, and builds with zero warnings.

**Steps.**
1. Create the seven source projects under `site/src/` with these SDKs, references and packages (no `Version` attribute anywhere):

   | Project | SDK | Project references | Framework and package references |
   |---|---|---|---|
   | `VirtualEconomyIndex.Domain` | `Microsoft.NET.Sdk` | none | none |
   | `VirtualEconomyIndex.Data` | `Microsoft.NET.Sdk` | Domain | `<FrameworkReference Include="Microsoft.AspNetCore.App" />` (needed by `IEndpointModule` and Identity); `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Relational`, `MySql.EntityFrameworkCore`, `MySqlConnector`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.Extensions.DependencyModel`, `Microsoft.Extensions.Caching.Hybrid`, `OpenTelemetry.Extensions.Hosting`, `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `OpenTelemetry.Instrumentation.AspNetCore`, `OpenTelemetry.Instrumentation.Http`, `OpenTelemetry.Instrumentation.Runtime`, `Sentry.Extensions.Logging` |
   | `VirtualEconomyIndex.Ingestion` | `Microsoft.NET.Sdk` | Domain, Data | none (ING-001 adds its own) |
   | `VirtualEconomyIndex.Notifications` | `Microsoft.NET.Sdk` | Domain, Data | none |
   | `VirtualEconomyIndex.Worker` | `Microsoft.NET.Sdk.Worker` | Domain, Data, Ingestion, Notifications | `Microsoft.Extensions.Hosting`, `Microsoft.EntityFrameworkCore.Design` (with `PrivateAssets="all"`; the Worker is the startup project for `dotnet ef`, data model section 6) |
   | `VirtualEconomyIndex.Web` | `Microsoft.NET.Sdk.Web` | Domain, Data | `Markdig`, `YamlDotNet`, `HtmlSanitizer` |
   | `VirtualEconomyIndex.Api` | `Microsoft.NET.Sdk.Web` | Domain, Data | `Microsoft.AspNetCore.OpenApi` |

2. In each source project create `AssemblyMarker.cs`: `namespace <ProjectName>; public static class AssemblyMarker { }` (gives every assembly one type, so empty projects compile and tests can find the assembly).
3. In `VirtualEconomyIndex.Web.csproj`, `VirtualEconomyIndex.Api.csproj` and `VirtualEconomyIndex.Worker.csproj` add `<InternalsVisibleTo Include="<ProjectName>.Tests" />`; add the same to the other four source projects. Web and Api get a temporary `Program.cs` with `var builder = WebApplication.CreateBuilder(args); var app = builder.Build(); app.Run(); public partial class Program;` and the Worker one with `Host.CreateApplicationBuilder(args).Build().Run();` (replaced in FND-012, FND-015 and FND-017; here they exist only so the projects compile).
4. Create the eight test projects under `site/tests/`: `VirtualEconomyIndex.Domain.Tests`, `.Data.Tests`, `.Ingestion.Tests`, `.Notifications.Tests`, `.Worker.Tests`, `.Web.Tests`, `.Api.Tests` (each `Microsoft.NET.Sdk`, referencing its one source project, packages `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `Microsoft.Extensions.TimeProvider.Testing`; Web.Tests and Api.Tests also `Microsoft.AspNetCore.Mvc.Testing`; Data.Tests, Worker.Tests, Web.Tests and Api.Tests also `Testcontainers.MySql`) and `VirtualEconomyIndex.EndToEnd` (no project reference; packages `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `Microsoft.Playwright`). Each test project gets `<Using Include="Xunit" />`.
5. In each test project create `SkeletonTests.cs` with one test `AssemblyLoads` that asserts `typeof(<ProjectName>.AssemblyMarker).Assembly` is not null; in the EndToEnd project the test asserts `true` and carries no trait (so `dotnet test` never reports "no tests").
6. Create `site/VirtualEconomyIndex.slnx` with `dotnet new sln --format slnx` and add all fifteen projects, source projects in the solution folder `/src/` and test projects in `/tests/`.
7. Run `dotnet restore site/VirtualEconomyIndex.slnx` and commit every generated `packages.lock.json`.

**Acceptance.**
- [ ] `dotnet sln site/VirtualEconomyIndex.slnx list` prints fifteen projects.
- [ ] `grep -R "Version=" site/src --include=*.csproj site/tests --include=*.csproj` prints nothing.
- [ ] The project references of every source project equal the table in step 1 (read the seven files).
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass, with 8 tests run.
- [ ] `dotnet restore site/VirtualEconomyIndex.slnx --locked-mode` passes on a clean clone.

**Out of scope.** Any type other than `AssemblyMarker`. The architecture test (FND-004). Real `Program.cs` files (FND-012, FND-015, FND-017).

### FND-004 Architecture test for forbidden references

- Phase: 0
- Size: S
- Model: standard
- Provides: none
- Depends on: FND-003
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.Domain.Tests/Architecture/`
- Read first: `docs/06-architecture.md` section 2.1; this file, "Conventions for every FND task"

**Goal.** A test fails the build when a project gains a reference that architecture section 2.1 forbids, so a later task cannot quietly break the layering.

**Steps.**
1. Create `Architecture/RepositoryLayout.cs`: `internal static class RepositoryLayout` with `string SiteDirectory` found by walking up from `AppContext.BaseDirectory` to the folder that contains `VirtualEconomyIndex.slnx`.
2. Create `Architecture/AllowedProjectReferences.cs`: a static `IReadOnlyDictionary<string, string[]>` with exactly the "May reference" column of section 2.1: Domain → none; Data → Domain; Ingestion → Domain, Data; Notifications → Domain, Data; Worker → Domain, Data, Ingestion, Notifications; Web → Domain, Data; Api → Domain, Data.
3. Create `Architecture/ProjectReferenceTests.cs`. Tests: (a) for every `site/src/*/*.csproj`, parse it with `XDocument`, read every `ProjectReference` `Include`, take the file name without extension, and assert each is in the allowed list of that project; the failure message names project and forbidden reference; (b) `VirtualEconomyIndex.Domain.csproj` contains no `PackageReference` and no `FrameworkReference`; (c) every folder under `site/src/` has an entry in the dictionary (a new project must be added to the table deliberately); (d) every `site/tests/<Name>.Tests/<Name>.Tests.csproj` references exactly one source project, `<Name>`; `VirtualEconomyIndex.EndToEnd.csproj` references no project; (e) no `.csproj` under `site/` contains the attribute `Version=` on a `PackageReference`.
4. Create `Architecture/SourceRuleTests.cs`: for every `*.cs` file under `site/src/VirtualEconomyIndex.Ingestion/` and `site/src/VirtualEconomyIndex.Notifications/`, assert the text does not contain `VirtualEconomyIndexDbContext` (section 2.1: these projects use the composition contracts of Data only). The test passes when the folders hold only `AssemblyMarker.cs`.

**Acceptance.**
- [ ] Adding `<ProjectReference Include="../VirtualEconomyIndex.Web/VirtualEconomyIndex.Web.csproj" />` to the Api project makes test (a) fail with a message naming both projects (try it, then revert).
- [ ] The five reference tests and the source rule test pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Rules inside a project (folder conventions are checked in review). Any analyser package.

### FND-005 Feature module contracts, module discovery and configuration fragments

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:IFeatureModule, contract:IEndpointModule, contract:ModuleDiscovery
- Depends on: FND-004
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Composition/IFeatureModule.cs`, `site/src/VirtualEconomyIndex.Data/Composition/IEndpointModule.cs`, `site/src/VirtualEconomyIndex.Data/Composition/ModuleDiscovery.cs`, `site/src/VirtualEconomyIndex.Data/Composition/ModuleCatalogue.cs`, `site/tests/VirtualEconomyIndex.Data.Tests/Composition/Discovery/`, `site/tests/VirtualEconomyIndex.Data.Tests/Configuration/Data.DiscoveryProbe.json`
- Read first: `docs/06-architecture.md` sections 2.3 (feature module, discovery) and 8 (first paragraph); `docs/01-decisions.md` REPO-3 and TECH-13; this file, "Conventions for every FND task"

**Goal.** A feature registers its services, endpoints and configuration by adding files in its own folder. The host finds them by scanning assemblies, so no parallel task ever edits `Program.cs` or a shared configuration file.

**Steps.**
1. Create `IFeatureModule.cs` and `IEndpointModule.cs` in namespace `VirtualEconomyIndex.Data.Composition`, with exactly the members written in architecture section 2.3.
2. Create `ModuleCatalogue.cs`: `public sealed class ModuleCatalogue` with `IReadOnlyList<Assembly> Assemblies`, `IReadOnlyList<IFeatureModule> FeatureModules`, `IReadOnlyList<IEndpointModule> EndpointModules`, and `public static ModuleCatalogue Load()`. `Load` (a) takes every library of `DependencyContext.Default.RuntimeLibraries` whose name starts with `VirtualEconomyIndex.` (ordinal) and loads it with `Assembly.Load(new AssemblyName(name))`, and adds the entry assembly; `Assembly.GetReferencedAssemblies` is not used; (b) finds every non-abstract class with a public parameterless constructor that implements `IFeatureModule`, and the same for `IEndpointModule`; (c) sorts each list by `Type.FullName` with ordinal comparison and creates one instance of each (a class that implements both interfaces is created once and appears in both lists). A second overload `Load(IEnumerable<Assembly> assemblies)` does (b) and (c) for given assemblies (used by tests).
3. Create `ModuleDiscovery.cs`, `public static class ModuleDiscovery`, with the two methods of section 2.3:
   - `AddVirtualEconomyIndexModules(this IHostApplicationBuilder builder)`: load the catalogue; register it as a singleton; list `Path.Combine(AppContext.BaseDirectory, "Configuration")/*.json`, sort by file name with ordinal comparison, and insert each as a JSON configuration source (`optional: false`, `reloadOnChange: false`) **at the front** of `builder.Configuration.Sources`, keeping their order among themselves, so that the sources the host builder added before (`appsettings.json`, `appsettings.<Environment>.json`, environment variables, command line) keep their higher precedence; then call `Register(builder.Services, builder.Configuration, builder.Environment)` on every feature module in catalogue order. A second call on the same builder throws `InvalidOperationException`.
   - `MapVirtualEconomyIndexEndpoints(this IEndpointRouteBuilder endpoints)`: resolve `ModuleCatalogue` from `endpoints.ServiceProvider` and call `MapEndpoints` on every endpoint module in catalogue order.
   `ModuleCatalogue` also exposes `IReadOnlyList<string> ConfigurationFragmentFileNames` (set by `AddVirtualEconomyIndexModules`) and `string Describe()`, which returns one line with the module count, the module type names and the fragment file names. Each `Program.cs` logs that line once at `Information` after the host is built.
4. Tests in `site/tests/VirtualEconomyIndex.Data.Tests/Composition/Discovery/`: `ModuleCatalogueTests` with two test modules declared in the test assembly (`AlphaProbeModule`, `BetaProbeModule`; one also implements `IEndpointModule`): order is ordinal by full name; an abstract module and a module without a parameterless constructor are skipped; `Load()` includes `VirtualEconomyIndex.Data` and `VirtualEconomyIndex.Domain`. `ModuleDiscoveryTests`: with `Host.CreateApplicationBuilder`, a module's `Register` is called once and receives a configuration that contains the key `DiscoveryProbe:Value` = `fragment` from `Configuration/Data.DiscoveryProbe.json` (the file sits in the test project and reaches the output through `Directory.Build.targets`); an in-memory source added after the builder was created with the same key overrides the fragment; an environment variable `DiscoveryProbe__Value` overrides the fragment; two fragments are loaded in ordinal file-name order (write a second one to a temporary base directory through an internal overload that takes the directory); a second call throws.

**Acceptance.**
- [ ] The two interfaces and the two extension methods have exactly the signatures of architecture section 2.3.
- [ ] `site/tests/VirtualEconomyIndex.Data.Tests/bin/Debug/net10.0/Configuration/Data.DiscoveryProbe.json` exists after a build.
- [ ] All tests of step 4 pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Calling the methods from a host (FND-012, FND-015, FND-017). Job, sitemap and navigation contracts (FND-006, FND-007).

### FND-006 Background job contracts and schedule options

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:IBackgroundJob, contract:IBackgroundJobSource, contract:AddBackgroundJob
- Depends on: FND-005
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Scheduling/IBackgroundJob.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/IBackgroundJobSource.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobContext.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobResult.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobScheduleOptions.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobScheduleReader.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/JobConfigurationException.cs`, `site/src/VirtualEconomyIndex.Worker/Scheduling/BackgroundJobServiceCollectionExtensions.cs`, `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Contracts/`
- Read first: `docs/06-architecture.md` sections 2.3 (background job), 4.1 and 8 (keys `Jobs:<Name>:*`); this file, "Conventions for every FND task"

**Goal.** The job contract every background job implements, the registration method every job module calls, and the reader that turns `Jobs:<Name>` into a schedule. The scheduler itself is FND-016 and FND-017.

**Steps.**
1. In namespace `VirtualEconomyIndex.Worker.Scheduling` create `IBackgroundJob.cs`, `JobContext.cs`, `JobResult.cs` and `IBackgroundJobSource.cs`, one type per file, exactly as written in architecture section 2.3.
2. `BackgroundJobServiceCollectionExtensions.cs`: `public static IServiceCollection AddBackgroundJob<TJob>(this IServiceCollection services) where TJob : class, IBackgroundJob` registers `TJob` as scoped and also `services.AddScoped<IBackgroundJob>(provider => provider.GetRequiredService<TJob>())`. Registering the same `TJob` twice registers it once. Add `AddBackgroundJobSource<TSource>() where TSource : class, IBackgroundJobSource` with the same rules.
3. `JobScheduleOptions.cs`: `public sealed record JobScheduleOptions(string Name, bool Enabled, int? IntervalSeconds, TimeOnly? DailyAtUtc, int TimeoutSeconds, int StartupDelaySeconds, bool RunAtStartup, IReadOnlyList<DayOfWeek> DaysOfWeek, int? DayOfMonth)`. An empty `DaysOfWeek` list and a null `DayOfMonth` mean every day.
4. `JobScheduleReader.cs`: `public static JobScheduleOptions Read(IConfiguration configuration, string jobName)`. The section is `Jobs:<jobName>`; a job name that contains `:` (`ConnectorPollingJob:Skinport`) addresses the nested section `Jobs:ConnectorPollingJob:Skinport`. Defaults: `Enabled` true, `TimeoutSeconds` 600, `StartupDelaySeconds` 10. Throw `JobConfigurationException` with a message naming the job and the key when: the section does not exist; neither or both of `IntervalSeconds` and `DailyAtUtc` are set; `IntervalSeconds` is below 1; `DailyAtUtc` is not `HH:mm`; `TimeoutSeconds` is below 1; `StartupDelaySeconds` is below 0; `DaysOfWeek` or `DayOfMonth` is set without `DailyAtUtc`; both `DaysOfWeek` and `DayOfMonth` are set; a `DaysOfWeek` entry is not an English day name (`Monday` to `Sunday`, case ignored); `DayOfMonth` is outside 1 to 28. The optional keys `Jobs:<Name>:DaysOfWeek` (a list of day names, read from a configuration array or from one comma-separated string) and `Jobs:<Name>:DayOfMonth` (int) make a `DailyAtUtc` job weekly or monthly (architecture sections 4.1 and 8). One exception: for a job whose name starts with `ConnectorPollingJob:`, when `IntervalSeconds` is absent or 0 the reader takes `Connectors:<ConnectorName>:PollingIntervalSeconds` (architecture section 4.2). The optional key `RunAtStartup` (bool, default false) is read into a seventh record member `bool RunAtStartup`; it only matters for `DailyAtUtc` jobs.
5. `JobScheduleOptions` gets `public DateTime GetNextRunUtc(DateTime nowUtc, DateTime? lastRunStartedAtUtc, DateTime schedulerStartedAtUtc)`: the first run of an interval job is `schedulerStartedAtUtc + StartupDelaySeconds`; a `DailyAtUtc` job first runs at the next occurrence of that time, or at `schedulerStartedAtUtc + StartupDelaySeconds` when `RunAtStartup` is true; later interval runs are `lastRunStartedAtUtc + IntervalSeconds`, or `nowUtc` when that is already past (a run never overlaps itself and missed ticks are not replayed); later daily runs are the next occurrence of `DailyAtUtc` after `nowUtc`. For a job with `DaysOfWeek` or `DayOfMonth`, "occurrence" means that time on the next day in Coordinated Universal Time that is one of the listed weekdays, or that has that day of the month; `RunAtStartup` still gives one run at start whatever the day.
6. Tests in `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Contracts/`: `JobScheduleReaderTests` (every rule of step 4, with in-memory configuration, including the nested connector name, the fallback key, `DaysOfWeek` as an array and as one string, and each rejected combination); `JobScheduleOptionsTests` (first run, interval run, late run, daily run before and after the time of day, daily run across midnight; a `DaysOfWeek` `Monday` job asked on a Tuesday runs the next Monday and asked on a Monday before the time runs that day; a `DayOfMonth` 1 job asked on the 15th runs on the 1st of the next month, across a year end too); `BackgroundJobServiceCollectionExtensionsTests` (two jobs resolve as two `IBackgroundJob` services in one scope; double registration resolves one).

**Acceptance.**
- [ ] The four contract types match architecture section 2.3 member for member.
- [ ] A job with no `Jobs:<Name>` section makes `JobScheduleReader.Read` throw `JobConfigurationException` whose message contains the job name.
- [ ] All tests of step 6 pass; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Running jobs, the MySQL lock and `job_runs` (FND-016). The timer loops and `Program.cs` (FND-017). Any real job (workstream ING).

### FND-007 Sitemap section and navigation entry contracts

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:ISitemapSectionProvider, contract:INavigationEntryProvider
- Depends on: FND-006
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Seo/Sitemaps/ISitemapSectionProvider.cs`, `site/src/VirtualEconomyIndex.Web/Seo/Sitemaps/SitemapFile.cs`, `site/src/VirtualEconomyIndex.Web/Seo/Sitemaps/SitemapUrl.cs`, `site/src/VirtualEconomyIndex.Web/Components/Navigation/INavigationEntryProvider.cs`, `site/src/VirtualEconomyIndex.Web/Components/Navigation/NavigationEntry.cs`, `site/src/VirtualEconomyIndex.Web/Components/Navigation/NavigationArea.cs`, `site/tests/VirtualEconomyIndex.Web.Tests/Composition/Contracts/`
- Read first: `docs/06-architecture.md` section 2.3 (sitemap section, navigation entry); this file, "Conventions for every FND task"

**Goal.** The two Web contracts through which page areas add sitemap sections and navigation entries without a central list (REPO-3). They are created in the skeleton so that workstreams SEO, DES, TLS and WEB can implement them in parallel from the first day.

**Steps.**
1. Create the three files in `Seo/Sitemaps/` (namespace `VirtualEconomyIndex.Web.Seo.Sitemaps`) with `ISitemapSectionProvider`, `SitemapFile` and `SitemapUrl` exactly as in architecture section 2.3, one type per file. The rest of this folder belongs to workstream SEO.
2. Create the three files in `Components/Navigation/` (namespace `VirtualEconomyIndex.Web.Components.Navigation`) with `INavigationEntryProvider`, `NavigationEntry` and `NavigationArea` exactly as in section 2.3. The rest of this folder belongs to workstream DES.
3. Add an XML documentation comment to each interface with the registration rule: "Register implementations as scoped services from the feature's own module: `services.AddScoped<ISitemapSectionProvider, …>()`. Never add to a central list."
4. Create `site/tests/VirtualEconomyIndex.Web.Tests/Composition/Contracts/ContractShapeTests.cs`: reflection tests that pin the shapes other workstreams compile against: `ISitemapSectionProvider` has the property `SectionName` and the methods `GetFilesAsync(CancellationToken)` returning `Task<IReadOnlyList<SitemapFile>>` and `GetUrlsAsync(string, CancellationToken)` returning `IAsyncEnumerable<SitemapUrl>`; `NavigationArea` has exactly the members `Header`, `HeaderGameMenu`, `Footer`, `AccountMenu` in that order; `NavigationEntry` has exactly the six constructor parameters of section 2.3 in order.

**Acceptance.**
- [ ] The six types exist, one per file, and match section 2.3.
- [ ] `ContractShapeTests` passes.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** `/sitemap.xml` and the sitemap providers (workstream SEO; SEO-011 leaves these files unchanged when they exist). `NavigationService`, header and footer (workstream DES).

### FND-008 Local development database with Docker Compose

- Phase: 0
- Size: S
- Model: standard
- Provides: none
- Depends on: FND-007
- Locks: infrastructure
- Owned paths: `infrastructure/compose.development.yaml`, `infrastructure/development.env.example`, `infrastructure/mysql/development/`
- Read first: `docs/06-architecture.md` sections 9.1 and 9.2; `docs/01-decisions.md` TECH-3 and TECH-9

**Goal.** One command starts a local MySQL 8.4 with the same character set, time zone and bulk-load settings as production, on the port and with the credentials the development connection string expects.

**Steps.**
1. Create `infrastructure/compose.development.yaml` with `name: virtualeconomyindex-development` and one service `mysql`: image `mysql:8.4.<newest patch>` (pin the patch; never the tag `8.4` or `latest`); `env_file: development.env`; environment `MYSQL_DATABASE=virtualeconomyindex`, `MYSQL_USER=virtualeconomyindex`, `MYSQL_PASSWORD=${MYSQL_APPLICATION_PASSWORD}`, `MYSQL_ROOT_PASSWORD=${MYSQL_ROOT_PASSWORD}`; ports `127.0.0.1:3307:3306`; volume `mysql-development-data:/var/lib/mysql`; bind mount `./mysql/development/conf.d:/etc/mysql/conf.d:ro` and `./mysql/development/initialise:/docker-entrypoint-initdb.d:ro`; health check `mysqladmin ping -h 127.0.0.1 -u root -p$$MYSQL_ROOT_PASSWORD` every 5 seconds, 20 retries.
2. Create `infrastructure/mysql/development/conf.d/virtualeconomyindex.cnf` under `[mysqld]`: `local_infile=ON`; `default-time-zone='+00:00'`; `character-set-server=utf8mb4`; `collation-server=utf8mb4_0900_ai_ci`; `skip-log-bin`; `ngram_token_size=2`; `innodb_buffer_pool_size=512M`; `max_connections=150`.
3. Create `infrastructure/mysql/development/initialise/01-grant-test-databases.sql`: `GRANT ALL PRIVILEGES ON \`virtualeconomyindex\_%\`.* TO 'virtualeconomyindex'@'%';` (lets the application user create scratch databases such as `virtualeconomyindex_restore_test`).
4. Create `infrastructure/development.env.example` with `MYSQL_ROOT_PASSWORD=development-only-root` and `MYSQL_APPLICATION_PASSWORD=development-only`, and a comment line: "Copy to development.env. These values are for the local machine only and match appsettings.Development.json."
5. Verify by running: `cp infrastructure/development.env.example infrastructure/development.env`, `docker compose -f infrastructure/compose.development.yaml up -d --wait mysql`, then with the `mysql` client inside the container as the application user: `SELECT VERSION()` starts with `8.4`; `SELECT @@local_infile, @@time_zone, @@character_set_server, @@collation_server` gives `1`, `+00:00`, `utf8mb4`, `utf8mb4_0900_ai_ci`. Record the output in the completion note.

**Acceptance.**
- [ ] `docker compose -f infrastructure/compose.development.yaml config` exits 0 and shows the pinned patch version.
- [ ] The four values of step 5 are in the completion note.
- [ ] `infrastructure/development.env` is ignored by git; the example file is tracked.

**Out of scope.** The production and staging Compose files and the production MySQL configuration (workstream OPS). Application containers in local development (the hosts run with `dotnet run`, architecture section 9.1).

### FND-009 Database context, migrator and provider verification

- Phase: 0
- Size: L
- Model: senior
- Provides: contract:VirtualEconomyIndexDbContext, contract:DatabaseMigrator, contract:IPostMigrationStep
- Depends on: FND-008
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Context/`, `site/src/VirtualEconomyIndex.Data/Composition/Migration/`, `site/src/VirtualEconomyIndex.Data/Configuration/Data.Database.json`, `site/.config/dotnet-tools.json`, `site/tests/VirtualEconomyIndex.Data.Tests/Context/`, `site/tests/VirtualEconomyIndex.Data.Tests/ProviderVerification/`
- Read first: `docs/06-architecture.md` sections 2.4, 8 (keys `ConnectionStrings:*`, `Database:*`), 9.1 and 9.4 (deploy step 3); `docs/07-data-model.md` sections 0 and 6; `docs/01-decisions.md` TECH-3 and REPO-4; this file, "Conventions for every FND task"

**Goal.** The empty database context that every later task fills through entity configurations (never by editing the context), the migrator every host runs with `--migrate`, and written proof that the provider chosen in TECH-3 does what the plan needs on MySQL 8.4.

**Steps.**
1. `Context/SnakeCaseNamer.cs`: `public static string ToSnakeCase(string name)`: lower-case; an underscore before every upper-case letter that is not first, and before the first digit of a digit run that follows a letter. `ObservedAtUtc` → `observed_at_utc`; `ChangePercent24Hours` → `change_percent_24_hours`; `Identifier` → `identifier`; `ListingUrl` → `listing_url`.
2. `Context/VirtualEconomyIndexDbContext.cs`: `public class VirtualEconomyIndexDbContext(DbContextOptions<VirtualEconomyIndexDbContext> options) : DbContext(options)`. It has **no `DbSet` properties**. `OnModelCreating` calls `modelBuilder.ApplyConfigurationsFromAssembly(typeof(VirtualEconomyIndexDbContext).Assembly)`, then `SnakeCaseNamingConvention.Apply(modelBuilder)`. `ConfigureConventions` sets the default for `string` properties to Unicode and for `decimal` to precision 18, scale 4 (data model section 0).
3. `Context/SnakeCaseNamingConvention.cs`: `public static void Apply(ModelBuilder modelBuilder)`: for every entity type, set the table name to `ToSnakeCase` of its current name and every column name to `ToSnakeCase` of the property name, **except** where a configuration set the name explicitly (`GetTableNameConfigurationSource()` or `GetColumnNameConfigurationSource()` is `ConfigurationSource.Explicit`). Key, index and foreign-key names are left to the entity configurations.
4. `Context/DatabaseOptions.cs` (`Database:CommandTimeoutSeconds`, int, default 30, range 1 to 600) and `Configuration/Data.Database.json` with that default. `Context/DatabaseServiceCollectionExtensions.cs`: `AddDatabase(this IServiceCollection services, IConfiguration configuration)` reads `ConnectionStrings:VirtualEconomyIndex`; registers `AddDbContext<VirtualEconomyIndexDbContext>(options => options.UseMySQL(connectionString, mysql => mysql.CommandTimeout(…)))` and a singleton `MySqlConnector.MySqlDataSource` built from the same string (for `MySqlBulkCopy` and raw SQL, architecture section 2.4). A missing connection string, or one without `AllowLoadLocalInfile=true` (case-insensitive), fails at host start with the message "ConnectionStrings:VirtualEconomyIndex is missing or lacks AllowLoadLocalInfile=true". `Context/DatabaseModule.cs` is the `IFeatureModule` that calls `AddDatabase` (the first real use of self-registration).
5. `Context/DesignTimeDbContextFactory.cs` (`IDesignTimeDbContextFactory<VirtualEconomyIndexDbContext>`): takes the connection string from the environment variable `ConnectionStrings__VirtualEconomyIndex`, otherwise the development string of architecture section 9.1. Create `site/.config/dotnet-tools.json` pinning `dotnet-ef` to the Entity Framework Core version of `Directory.Packages.props`.
6. `Composition/Migration/IPostMigrationStep.cs`: `public interface IPostMigrationStep { int Order { get; } Task ExecuteAsync(CancellationToken cancellationToken); }`. Implementations are registered as scoped services by feature modules (the first one is partition maintenance in workstream DAT).
7. `Composition/Migration/DatabaseMigrator.cs`: `public static async Task<int> RunAsync(IServiceProvider services, CancellationToken cancellationToken)`. In a new scope: open a dedicated `MySqlConnector` connection and run `SELECT GET_LOCK(@name, 120)` where the name is `<database name>:migrations` (the database name from the connection string; the lock is server-wide, and production and staging share one MySQL server, architecture section 9.2); if the result is not 1 throw `TimeoutException`; call `context.Database.MigrateAsync`; run every `IPostMigrationStep` ordered by `Order` then full type name; `RELEASE_LOCK` in `finally`; log applied migration names and each step; return the number of migrations applied.
8. Tests without a database in `site/tests/VirtualEconomyIndex.Data.Tests/Context/`: `SnakeCaseNamerTests` (the four examples plus `SalesCountLast24Hours`, `IsActive`, `A`); `SnakeCaseNamingConventionTests` (build a model from a test-only context with one probe entity: default names are converted; a name set with `ToTable("custom")` or `HasColumnName("attributes")` is kept); `DatabaseModuleTests` (missing connection string and missing `AllowLoadLocalInfile` both fail with the message of step 4).
9. Provider verification in `site/tests/VirtualEconomyIndex.Data.Tests/ProviderVerification/`, trait `Category=Integration`, one Testcontainers `mysql:8.4` container started by a class fixture in this folder with command arguments `--local-infile=1 --character-set-server=utf8mb4 --collation-server=utf8mb4_0900_ai_ci`. A test-only `ProviderVerificationDbContext` (plain `DbContext`, applies `SnakeCaseNamingConvention`) maps a probe entity with a `long` key, a `decimal`, a `DateTime`, a `DateOnly`, an enumeration stored by name and a `bool`, plus the ASP.NET Core Identity entity types with `long` keys (`IdentityUser<long>`, `IdentityRole<long>` and the five related types, mapped by hand to the table names of architecture section 7). Tests, lettered as in architecture section 2.4:
   - (a) `VirtualEconomyIndexDbContext.Database.MigrateAsync()` on an empty database succeeds, creates the migrations history table, and two concurrent calls of `DatabaseMigrator.RunAsync` both return without error (the migration lock works); a second database on the same server can migrate while the first holds its lock.
   - (b) With `AddIdentityCore<IdentityUser<long>>().AddRoles<IdentityRole<long>>().AddEntityFrameworkStores<ProviderVerificationDbContext>()`: create a user without a password, add an external login, find the user by login, add a claim, delete the user.
   - (c) After `EnsureCreatedAsync`, `information_schema.columns` shows the probe table and columns in `snake_case`, `BIGINT` for the key, `decimal(18,4)`, `datetime(0)` when the configuration asks for precision 0, `date`, `varchar(32)` and `tinyint(1)`.
   - (d) `MySqlBulkCopy` with `ConflictOption = MySqlBulkCopyConflictOption.Ignore` inserts 1,000 rows of which 10 repeat an existing primary key; the table ends with the expected count and no exception.
   - (e) One connection string (with `AllowLoadLocalInfile=true`) opens a connection through `MySql.Data` (Entity Framework Core) and through `MySqlConnector`.
10. Verify the command of data model section 6 by hand against the database of FND-008: `dotnet ef migrations add ProviderVerification --project site/src/VirtualEconomyIndex.Data --startup-project site/src/VirtualEconomyIndex.Worker` creates an empty migration; `dotnet ef database update` applies it; `dotnet ef database update 0` and `dotnet ef migrations remove` undo it. **Commit no migration**: the folder `Migrations/` belongs to workstream DAT and the first migration is `LaunchCatalogue`. Record the four command results.
11. If (a), (b) or (c) fails and cannot be fixed inside the owned paths, apply the stop rule and name the fallback of architecture section 2.4 (`Microting.EntityFrameworkCore.MySql`) in "Follow-up needed"; switching provider is a change to TECH-3 and is not done in this task.

**Acceptance.**
- [ ] `grep -c "DbSet<" site/src/VirtualEconomyIndex.Data/Context/VirtualEconomyIndexDbContext.cs` prints 0.
- [ ] Tests (a) to (e) pass against `mysql:8.4`, and the completion note has one "Verified facts" line per letter plus the results of step 10.
- [ ] `git status` shows no file under `site/src/VirtualEconomyIndex.Data/Migrations/`.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Entities, entity configurations and migrations (workstream DAT). The shared `MySqlContainerFixture` and `DatabaseFixture` (DAT-009, DAT-035). The `--migrate` argument (FND-011). `ApplicationUser` (workstream DAT).

### FND-010 Host defaults: logging, Sentry, OpenTelemetry, time

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:HostDefaults
- Depends on: FND-009
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Composition/Hosting/`, `site/tests/VirtualEconomyIndex.Data.Tests/Composition/Hosting/`
- Read first: `docs/06-architecture.md` sections 8 (keys `Sentry:Dsn`, `OpenTelemetry:*`), 9.7 (log fields, last paragraph) and 11 (leaked secrets row); `docs/01-decisions.md` HOST-7 and TECH-13; this file, "Conventions for every FND task"

**Goal.** One method gives all three hosts the same logging format, exception reporting, telemetry export and clock, so that each `Program.cs` stays a few lines and never changes.

**Steps.**
1. `Composition/Hosting/HostDefaults.cs`: `public static IHostApplicationBuilder AddVirtualEconomyIndexHostDefaults(this IHostApplicationBuilder builder, string serviceName)`. `serviceName` is `web`, `api` or `worker`. It does steps 2 to 6 and then calls `builder.AddVirtualEconomyIndexModules()`.
2. Time: `services.TryAddSingleton(TimeProvider.System)`.
3. Logging: clear the default providers; add the console with a custom formatter `Composition/Hosting/JsonLineConsoleFormatter.cs` (formatter name `json-line`). It writes one JSON object per line with exactly these properties, in this order, omitting the ones that have no value: `timestamp` (Coordinated Universal Time, ISO 8601 with `Z`), `level`, `category`, `message` (the rendered message), `exception` (type, message and stack), `traceId` (from `Activity.Current`), `serviceName`, and from the active logging scopes `jobName`, `jobRunIdentifier`, `connectorName`. In the `Development` environment the simple console formatter is used instead (single line, Coordinated Universal Time) unless `Logging:Console:FormatterName` is set. Default levels: `Information`; `Microsoft.AspNetCore` and `Microsoft.EntityFrameworkCore` at `Warning`; `Microsoft.EntityFrameworkCore.Database.Command` at `Warning`. Levels remain overridable through `Logging:LogLevel:*`.
4. `Composition/Hosting/LogRedaction.cs`: `public static string RedactEmailAddress(string emailAddress)` (keeps the first character and the domain: `j***@example.com`) and `public static string RedactClientAddress(IPAddress address)` (IPv4: last octet zeroed; IPv6: last 80 bits zeroed). Add an XML comment with the rule of section 9.7: logs never contain email addresses, tokens, keys or full client addresses.
5. Sentry: when `Sentry:Dsn` is not empty, `builder.Logging.AddSentry(options => …)` with `Dsn`, `Environment` = host environment name, `Release` = the `SENTRY_RELEASE` environment variable when set, `MinimumEventLevel = Error`, `MinimumBreadcrumbLevel = Information`, `SendDefaultPii = false`, and the tag `service` = `serviceName`. With an empty value nothing is registered and nothing is logged about it except one `Information` line "Sentry disabled".
6. OpenTelemetry: when `OpenTelemetry:Endpoint` is not empty, `services.AddOpenTelemetry().ConfigureResource(resource => resource.AddService(serviceName: "virtualeconomyindex-" + serviceName, serviceVersion: <informational version>).AddAttributes(deployment.environment))` with tracing (`AddAspNetCoreInstrumentation` filtered to skip paths starting with `/health/`, `AddHttpClientInstrumentation`, source `VirtualEconomyIndex`) and metrics (`AddAspNetCoreInstrumentation`, `AddHttpClientInstrumentation`, `AddRuntimeInstrumentation`, meter `VirtualEconomyIndex`), each exported with the OpenTelemetry protocol exporter to `OpenTelemetry:Endpoint` with `OpenTelemetry:Headers` and protocol `HttpProtobuf`. Create `Composition/Hosting/Telemetry.cs` with `public static readonly ActivitySource ActivitySource = new("VirtualEconomyIndex")` and `public static readonly Meter Meter = new("VirtualEconomyIndex")` for other workstreams. Trace sampling ratio comes from `OpenTelemetry:TraceSampleRatio` (default 0.1).
7. `Composition/Hosting/HostDefaultsOptions.cs` binds `Sentry:Dsn`, `OpenTelemetry:Endpoint`, `OpenTelemetry:Headers`, `OpenTelemetry:TraceSampleRatio` (range 0 to 1). No fragment sets the three secrets; they arrive as `Sentry__Dsn`, `OpenTelemetry__Endpoint` and `OpenTelemetry__Headers` (architecture section 9.5).
8. Tests in `site/tests/VirtualEconomyIndex.Data.Tests/Composition/Hosting/`: `JsonLineConsoleFormatterTests` (a log entry inside scopes with `jobName` and `jobRunIdentifier` produces one line that parses as JSON with exactly the expected property names; the timestamp ends in `Z`; an exception is included; a message with a line break stays on one line); `LogRedactionTests`; `HostDefaultsTests` (with empty configuration the host builds and no Sentry or OpenTelemetry service is registered; with `OpenTelemetry:Endpoint` set a `TracerProvider` resolves; with `Sentry:Dsn` set to a syntactically valid test value the Sentry logger provider is registered; `TimeProvider` resolves; a `TraceSampleRatio` of 2 fails at start).

**Acceptance.**
- [ ] A host built with `AddVirtualEconomyIndexHostDefaults("worker")` in the `Production` environment writes log lines that each parse as one JSON object with the property names of step 3.
- [ ] No secret value has a default in code or in a committed file (`grep -R "Dsn" site/src --include=*.json` prints nothing).
- [ ] All tests of step 8 pass; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Dashboards, alert rules, the metrics collector for the server and MySQL, Uptime Kuma (workstream OPS). Job and connector metrics (workstream ING uses `Telemetry.Meter`).

### FND-011 Health endpoints and host commands

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:IHostCommand, contract:HealthEndpoints
- Depends on: FND-010
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Composition/Health/`, `site/src/VirtualEconomyIndex.Data/Composition/Commands/`, `site/tests/VirtualEconomyIndex.Data.Tests/Composition/Health/`, `site/tests/VirtualEconomyIndex.Data.Tests/Composition/Commands/`
- Read first: `docs/06-architecture.md` sections 3.3 (last table row), 3.8 (health), 9.1 (last paragraph) and 9.4 (deploy script steps 3 and 5); this file, "Conventions for every FND task"

**Goal.** `GET /health/live` and `GET /health/ready` for the Web and Api hosts, and a small command contract through which a host runs one command and exits (`--migrate` now; `--run-job`, `--seed-sample-data` and others later) without any later edit of `Program.cs`.

**Steps.**
1. `Composition/Commands/IHostCommand.cs`: `public interface IHostCommand { string Name { get; } Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken); }`. `Name` is the argument without the two leading hyphens (`migrate`). The return value is the process exit code. Commands are registered as scoped services by feature modules (`services.AddScoped<IHostCommand, …>()`).
2. `Composition/Commands/HostCommandRunner.cs`: `public static async Task<int?> TryRunAsync(IHost host, string[] arguments, CancellationToken cancellationToken = default)`. When `arguments[0]` starts with `--` and equals `--` + `Name` of a registered command (ordinal), create a scope, call `ExecuteAsync` with the remaining arguments, and return its result; an exception is logged at `Critical` and gives 1. Otherwise return `null` (the host then starts normally; unknown arguments are not an error, because other workstreams read their own arguments). Two commands with the same name throw `InvalidOperationException`. The host's hosted services are **not** started for a command.
3. `Composition/Commands/MigrateHostCommand.cs` (`Name` `migrate`): calls `DatabaseMigrator.RunAsync` and returns 0. `Composition/Commands/HostCommandsModule.cs` registers it.
4. `Composition/Health/DatabaseReadyHealthCheck.cs` (`IHealthCheck`): healthy when `context.Database.CanConnectAsync` is true and `GetPendingMigrationsAsync` is empty; unhealthy with the description `database unreachable` or `pending migrations: <count>`. Time limit 5 seconds.
5. `Composition/Health/HealthEndpoints.cs`: `public static IServiceCollection AddVirtualEconomyIndexHealthChecks(this IServiceCollection services)` (registers the check with the tag `ready`) and `public static IEndpointRouteBuilder MapVirtualEconomyIndexHealthEndpoints(this IEndpointRouteBuilder endpoints)`: `GET /health/live` answers 200 `{"status":"live"}` and runs no check; `GET /health/ready` runs the checks tagged `ready` and answers 200 `{"status":"ready"}` or 503 `{"status":"not-ready","checks":{"database":"<description>"}}`. Both send `Cache-Control: private, no-store`, are excluded from rate limiting (`DisableRateLimiting()`), from output caching and from the OpenAPI document, and allow anonymous access. `Composition/Health/HealthModule.cs` calls `AddVirtualEconomyIndexHealthChecks`.
6. Tests: `HostCommandRunnerTests` (no arguments → `null`; `--unknown` → `null`; a registered probe command receives the remaining arguments and its exit code is returned; a throwing command gives 1; duplicate names throw; `Host.CreateApplicationBuilder(["--migrate"])` and `(["--run-job", "X"])` build without a configuration error). `HealthEndpointsTests` with a minimal `WebApplication` on the test server: live is 200 without any database; ready is 503 with `database unreachable` when the connection string points to a closed port. Integration test (trait `Category=Integration`, own Testcontainers `mysql:8.4` fixture in this folder): after `MigrateHostCommand` returns 0, ready is 200.

**Acceptance.**
- [ ] Both routes exist with the exact JSON bodies and the `Cache-Control` header of step 5.
- [ ] The tests of step 6 pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Calling these from a `Program.cs` (FND-012, FND-015, FND-017). The worker heartbeat file and `--run-job` (FND-017). `--seed-sample-data` (workstream DAT registers an `IHostCommand` named `seed-sample-data`).

### FND-012 Web host

- Phase: 0
- Size: M
- Model: senior
- Provides: none
- Depends on: FND-011
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Program.cs`, `site/src/VirtualEconomyIndex.Web/appsettings.json`, `site/src/VirtualEconomyIndex.Web/appsettings.Development.json`, `site/src/VirtualEconomyIndex.Web/Properties/launchSettings.json`, `site/src/VirtualEconomyIndex.Web/Hosting/`, `site/tests/VirtualEconomyIndex.Web.Tests/Hosting/`
- Read first: `docs/06-architecture.md` sections 1 (page view, cache miss), 2.3 (discovery), 3.1 (rule 2), 3.3, 3.6, 3.7, 3.8, 7 (identity, first paragraph) and 9.1; `docs/01-decisions.md` HOST-2, REPO-3, TECH-2, TECH-12; this file, "Conventions for every FND task"

**Goal.** The Web host's `Program.cs`, written once. After this task no task edits it: services, middleware, pages and endpoints arrive through modules, startup filters and file paths.

**Steps.**
1. `Hosting/WebHostServiceCollectionExtensions.cs`, method `AddWebHostServices(this IServiceCollection services, IConfiguration configuration)`: `AddRazorPages()`; `Configure<RouteOptions>` with `LowercaseUrls = true` and `AppendTrailingSlash = true`; `AddLocalization(options => options.ResourcesPath = "Resources")` with view localisation; request localisation with the single culture `en-US` for formatting and `en` for interface text and **no request culture providers** (the culture never depends on the request, HOST-2); `AddOutputCache()` (policies come from SEO-008); `AddRateLimiter(_ => { })` (policies come from FND-014); `AddAuthentication()`; `AddAuthorization()`; `AddAntiforgery()`; `AddHybridCache()`; `AddProblemDetails()`; `AddHttpContextAccessor()`; data protection with application name `virtualeconomyindex` and, when `DataProtection:KeysDirectory` is not empty, `PersistKeysToFileSystem` to that directory (architecture section 7); forwarded headers options: `ForwardedHeaders.XForwardedFor | XForwardedProto`, `ForwardLimit` 2, known networks from the list `ForwardedHeaders:KnownNetworks`.
2. `Hosting/HostPipelineStartupFilter.cs` (`IStartupFilter`): adds, in this order, `UseForwardedHeaders()`, `UseExceptionHandler("/errors/500/")`, `UseStatusCodePagesWithReExecute("/errors/{0}/")`, then `next`. `AddWebHostServices` registers it. Because `Program.cs` calls `AddWebHostServices` **before** `AddVirtualEconomyIndexHostDefaults`, this filter is registered before every module's startup filter and therefore wraps them (the URL middleware of workstream SEO runs inside it).
3. `Program.cs`, complete:
   ```csharp
   var builder = WebApplication.CreateBuilder(args);
   builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
   builder.Services.AddWebHostServices(builder.Configuration);
   builder.AddVirtualEconomyIndexHostDefaults("web");

   var app = builder.Build();
   app.Logger.LogInformation("{ModuleSummary}", app.Services.GetRequiredService<ModuleCatalogue>().Describe());
   var exitCode = await HostCommandRunner.TryRunAsync(app, args);
   if (exitCode is not null) { return exitCode.Value; }

   app.UseStaticFiles(StaticFileSettings.Create());
   app.UseRouting();
   app.UseRequestLocalization();
   app.UseRateLimiter();
   app.UseAuthentication();
   app.UseAuthorization();
   app.UseAntiforgery();
   app.UseOutputCache();
   app.MapRazorPages();
   app.MapVirtualEconomyIndexEndpoints();
   app.MapVirtualEconomyIndexHealthEndpoints();
   await app.RunAsync();
   return 0;

   public partial class Program;
   ```
4. `Hosting/StaticFileSettings.cs`: `Create()` returns `StaticFileOptions` whose `OnPrepareResponse` sets `Cache-Control: public, max-age=31536000, immutable` when the request has a `v` query parameter and `public, max-age=3600` otherwise.
5. `appsettings.json`: `"ForwardedHeaders": { "KnownNetworks": [ "127.0.0.0/8", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16" ] }`, `"DataProtection": { "KeysDirectory": "" }`, `"AllowedHosts": "*"`. `appsettings.Development.json`: the connection string of architecture section 9.1 under `ConnectionStrings:VirtualEconomyIndex`. `Properties/launchSettings.json`: one profile `http`, `applicationUrl` `http://localhost:5080`, `ASPNETCORE_ENVIRONMENT` `Development`, `launchBrowser` false.
6. Tests in `site/tests/VirtualEconomyIndex.Web.Tests/Hosting/` with `WebApplicationFactory<Program>`: `WebHostTests`: `GET /health/live` is 200; the response has no `Server` header and no `Set-Cookie` header; `GET /does-not-exist/` is 404 with no `Set-Cookie`; a request with `X-Forwarded-Proto: https` from the loopback address makes `HttpContext.Request.Scheme` `https` (read through a test endpoint module in the test assembly, which also proves that `MapVirtualEconomyIndexEndpoints` finds modules); `CultureInfo.CurrentCulture` inside a request is `en-US` whatever `Accept-Language` says; a file under a temporary web root is served with the two `Cache-Control` values of step 4. `PipelineOrderTests`: a probe startup filter registered by a test module runs after forwarded headers were applied and its thrown exception is turned into status 500 by the handler.

**Acceptance.**
- [ ] `Program.cs` equals step 3 apart from `using` lines.
- [ ] `dotnet run --project site/src/VirtualEconomyIndex.Web` listens on `http://localhost:5080` and `curl -i http://localhost:5080/health/live` answers 200.
- [ ] The tests of step 6 pass; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Security headers (FND-013). Rate limit policies (FND-014). Layout, error pages, style sheets (workstream DES). URL normalisation, redirects, output cache policies (workstream SEO). Identity, the session cookie and `/account/state.json` (workstream ACC).

### FND-013 Security headers

- Phase: 0
- Size: S
- Model: standard
- Provides: none
- Depends on: FND-012
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/SecurityHeaders/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.SecurityHeaders.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/SecurityHeaders/`
- Read first: `docs/06-architecture.md` sections 3.8 (security headers) and 8 (keys `Security:*`, `Advertising:Enabled`); `docs/01-decisions.md` HOST-2

**Goal.** Every response of the Web host carries the security headers and the content security policy of architecture section 3.8, built from configuration.

**Steps.**
1. `SecurityHeadersOptions.cs`, bound from section `Security`: `string[] ImageSources`; nested `ContentSecurityPolicy` with `string[] AdditionalScriptSources`, `AdditionalStyleSources`, `AdditionalImageSources`, `AdditionalConnectSources`, `AdditionalFrameSources`; `bool StrictTransportSecurityEnabled` (default true). `Configuration/Web.SecurityHeaders.json` holds the defaults: `ImageSources` = `https://community.cloudflare.steamstatic.com`, `https://community.akamai.steamstatic.com`, `https://steamcdn-a.akamaihd.net` (verify the Steam image hosts against one real item image URL and record them); every `Additional*Sources` empty.
2. `ContentSecurityPolicyBuilder.cs`: `string Build(SecurityHeadersOptions options, bool advertisingEnabled)` returns the policy of section 3.8 on one line, directives separated by `; `, in the order written there. The `Additional*Sources` are appended to their directive only when `advertisingEnabled` is true (read from `Advertising:Enabled`, default false); `AdditionalFrameSources`, when used, add a `frame-src 'self' …` directive.
3. `SecurityHeadersMiddleware.cs`: registers `Response.OnStarting` and sets, when absent: `Strict-Transport-Security: max-age=31536000; includeSubDomains` (only when enabled and the request scheme is `https`), `X-Content-Type-Options: nosniff`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy: geolocation=(), camera=(), microphone=()`, `Content-Security-Policy` (the built value, computed once and recomputed when options change). A response that already has a `Content-Security-Policy` header keeps it.
4. `SecurityHeadersStartupFilter.cs` (`IStartupFilter`) adds the middleware; `SecurityHeadersServiceCollectionExtensions.cs` (`AddSecurityHeaders`) and `SecurityHeadersModule.cs` register options and filter.
5. Tests: `ContentSecurityPolicyBuilderTests` (the default policy equals the text of section 3.8 with the three image hosts; additional sources are absent when advertising is off and present when on); `SecurityHeadersIntegrationTests` with `WebApplicationFactory<Program>`: `/health/live`, a 404 and a response short-circuited by a probe startup filter of a test module all carry the five headers (HSTS only with `X-Forwarded-Proto: https`).

**Acceptance.**
- [ ] `curl -sI http://localhost:5080/health/live` shows `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy` and `Content-Security-Policy`.
- [ ] No header value is a constant outside `ContentSecurityPolicyBuilder` and `SecurityHeadersMiddleware`; every source list comes from configuration.
- [ ] The tests pass; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Headers of the Api host and of embeds (workstream API). The advertising and consent source lists (workstream MON sets them in its own fragment or environment).

### FND-014 Rate limiting policies and client address

- Phase: 0
- Size: M
- Model: senior
- Provides: contract:RateLimitingPolicyNames
- Depends on: FND-013
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/RateLimiting/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.RateLimiting.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/RateLimiting/`
- Read first: `docs/06-architecture.md` sections 3.8 (limiter table, client address) and 8 (keys `RateLimiting:*`); `docs/01-decisions.md` HOST-2

**Goal.** The five origin rate limiters of architecture section 3.8 exist with their defaults in configuration, keyed on the real client address behind Cloudflare and Caddy, and later tasks apply them by name.

**Steps.**
1. `RateLimitingPolicyNames.cs`: constants `Pages`, `Search`, `SignIn`, `MagicLink`, `AccountWrite` (value equals name).
2. `RateLimitingOptions.cs`: `Dictionary<string, RateLimiterSettings> Limiters` bound from section `RateLimiting`; `RateLimiterSettings` has `PermitLimit` (1 to 100000) and `WindowSeconds` (1 to 86400). `Configuration/Web.RateLimiting.json` holds the defaults of section 3.8: `Pages` 120 per 60; `Search` 30 per 60; `SignIn` 10 per 900; `MagicLink` 3 per 3600; `AccountWrite` 60 per 60. Start fails when one of the five names has no entry.
3. `IClientAddressResolver.cs` and `ClientAddressResolver.cs`: `IPAddress Resolve(HttpContext httpContext)`. Return the parsed `CF-Connecting-IP` header only when the forwarded headers middleware accepted the proxy for this request (it then adds the request header `X-Original-For`); otherwise return `Connection.RemoteIpAddress`. An unparsable header is ignored. Never log the full address (use `LogRedaction.RedactClientAddress`).
4. `RateLimitingServiceCollectionExtensions.cs` (`AddRateLimiting`) and `RateLimitingModule.cs` configure `RateLimiterOptions`:
   - `GlobalLimiter`: a fixed-window limiter from `Pages`, partitioned by client address, applied to every request except paths starting with `/health/` (static files never reach the limiter because `UseStaticFiles` runs earlier).
   - Named policies `Search` and `SignIn`, partitioned by client address; `AccountWrite`, partitioned by the signed-in user's name identifier claim, falling back to the client address. Pages and endpoints apply them with `[EnableRateLimiting(RateLimitingPolicyNames.Search)]` or `RequireRateLimiting(…)`.
   - `RejectionStatusCode` 429; `OnRejected` sets `Retry-After` (whole seconds, from the lease metadata, otherwise the window length) and `Cache-Control: no-store`.
   - Options are read with `IOptionsMonitor`, so a changed limit applies to new partitions without a restart.
5. `IRateLimitGate.cs` and `RateLimitGate.cs` (singleton): `ValueTask<RateLimitGateResult> TryAcquireAsync(string limiterName, string partitionKey, CancellationToken cancellationToken)` with `record RateLimitGateResult(bool IsAllowed, int RetryAfterSeconds)`. It serves limits whose key is known only inside a handler; `MagicLink` is used this way by workstream ACC with the normalised email address as the key. Unknown limiter names throw `ArgumentException`.
6. Tests: `ClientAddressResolverTests` (header trusted with `X-Original-For` present, ignored without it, ignored when unparsable); `RateLimitGateTests` with `FakeTimeProvider` (fourth `MagicLink` call within an hour is refused with a positive retry time; allowed again after the window; two keys do not share a budget); `RateLimitingIntegrationTests` with `WebApplicationFactory<Program>` and `RateLimiting:Pages:PermitLimit` overridden to 3: the fourth request to a test endpoint answers 429 with `Retry-After` and `Cache-Control: no-store`; `/health/live` is never limited; two different `CF-Connecting-IP` values have separate budgets when the request comes from loopback with `X-Forwarded-For`.

**Acceptance.**
- [ ] The five defaults in `Web.RateLimiting.json` equal the table of section 3.8.
- [ ] The tests of step 6 pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Applying `Search`, `SignIn`, `MagicLink` and `AccountWrite` to real pages (workstreams WEB and ACC). API key limits (workstream API, `Api/Shared/`). Cloudflare firewall rules (workstream OPS).

### FND-015 Api host

- Phase: 0
- Size: M
- Model: senior
- Provides: none
- Depends on: FND-014
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Api/Program.cs`, `site/src/VirtualEconomyIndex.Api/appsettings.json`, `site/src/VirtualEconomyIndex.Api/appsettings.Development.json`, `site/src/VirtualEconomyIndex.Api/Properties/launchSettings.json`, `site/src/VirtualEconomyIndex.Api/Hosting/`, `site/tests/VirtualEconomyIndex.Api.Tests/Hosting/`
- Read first: `docs/06-architecture.md` sections 2.3 (discovery), 3.8 (health), 6 (OpenAPI route, envelope and error format, caching) and 9.1; `docs/01-decisions.md` HOST-4 and REPO-3; this file, "Conventions for every FND task"

**Goal.** The Api host's `Program.cs`, written once. Resources, embeds, key authentication and limits arrive later as modules of workstream API.

**Steps.**
1. `Hosting/ApiHostServiceCollectionExtensions.cs`, method `AddApiHostServices(this IServiceCollection services, IConfiguration configuration)`: `AddProblemDetails()` (errors are `application/problem+json` with `traceId`, section 6); `AddOpenApi("v1")`; `AddOutputCache()`; `AddRateLimiter(_ => { })`; `AddAuthentication()`; `AddAuthorization()`; `AddCors()`; `AddHybridCache()`; `ConfigureHttpJsonOptions` with camelCase property names and `DateTime` written as ISO 8601 with `Z`; forwarded headers options as in FND-012 step 1 from `ForwardedHeaders:KnownNetworks`.
2. `Hosting/ApiPipelineStartupFilter.cs` (`IStartupFilter`): `UseForwardedHeaders()`, `UseExceptionHandler()`, `UseStatusCodePages()`, then `next`. Registered by `AddApiHostServices`, which `Program.cs` calls before the host defaults.
3. `Program.cs`, complete:
   ```csharp
   var builder = WebApplication.CreateBuilder(args);
   builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
   builder.Services.AddApiHostServices(builder.Configuration);
   builder.AddVirtualEconomyIndexHostDefaults("api");

   var app = builder.Build();
   app.Logger.LogInformation("{ModuleSummary}", app.Services.GetRequiredService<ModuleCatalogue>().Describe());
   var exitCode = await HostCommandRunner.TryRunAsync(app, args);
   if (exitCode is not null) { return exitCode.Value; }

   app.UseRouting();
   app.UseCors();
   app.UseRateLimiter();
   app.UseAuthentication();
   app.UseAuthorization();
   app.UseOutputCache();
   app.MapOpenApi("/openapi/{documentName}.json");
   app.MapVirtualEconomyIndexEndpoints();
   app.MapVirtualEconomyIndexHealthEndpoints();
   await app.RunAsync();
   return 0;

   public partial class Program;
   ```
4. `appsettings.json`: the `ForwardedHeaders:KnownNetworks` list of FND-012 and `"AllowedHosts": "*"`. `appsettings.Development.json`: the development connection string. `Properties/launchSettings.json`: profile `http`, `http://localhost:5081`, `Development`, `launchBrowser` false.
5. Tests in `site/tests/VirtualEconomyIndex.Api.Tests/Hosting/` with `WebApplicationFactory<Program>`: `/health/live` is 200; `/openapi/v1.json` is 200 and parses as JSON with an `openapi` property; an unknown route answers 404 with content type `application/problem+json`; a test endpoint module that throws answers 500 as `application/problem+json` containing `traceId` and no stack trace; a test endpoint returning a record with a `DateTime` (kind `Utc`) and a property `GeneratedAtUtc` serialises as `generatedAtUtc` ending in `Z`; no response has a `Server` header.

**Acceptance.**
- [ ] `Program.cs` equals step 3 apart from `using` lines.
- [ ] `dotnet run --project site/src/VirtualEconomyIndex.Api` listens on `http://localhost:5081` and `/health/live` answers 200.
- [ ] The tests of step 5 pass; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** The envelope, key authentication, tier limits, endpoints, embeds and their headers (workstream API). The cross-origin policy content (workstream API configures `CorsOptions` from its module).

### FND-016 Job runner: lock, run record, timeout, failure handling

- Phase: 0
- Size: L
- Model: senior
- Provides: contract:IJobRunRecorder
- Depends on: FND-015
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Scheduling/Running/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Running/`
- Read first: `docs/06-architecture.md` sections 2.3 (background job), 4.1 and 9.2 (staging shares the MySQL container); `docs/07-data-model.md` section 2.6 (table `job_runs` only); this file, "Conventions for every FND task"

**Goal.** One class runs one job once, obeying every rule of architecture section 4.1: no overlap across processes, a `job_runs` row per run, a time limit, and failures that never stop the worker.

**Steps.**
1. `Running/JobRunStatusNames.cs`: constants `Running`, `Succeeded`, `Failed`, `Skipped` (the values stored in `job_runs.status`).
2. `Running/IJobRunRecorder.cs`: `Task<long> StartAsync(string jobName, DateTime startedAtUtc, CancellationToken cancellationToken)`; `Task CompleteAsync(long jobRunIdentifier, string status, DateTime finishedAtUtc, int processedCount, int failedCount, string? summary, string? errorText, CancellationToken cancellationToken)`; `Task RecordSkippedAsync(string jobName, DateTime atUtc, string summary, CancellationToken cancellationToken)`; `Task<DateTime?> GetPreviousSuccessStartedAtUtcAsync(string jobName, CancellationToken cancellationToken)`.
3. `Running/MySqlJobRunRecorder.cs`: implements it with parameterised SQL through the singleton `MySqlConnector.MySqlDataSource` (FND-009) against the table `job_runs` with exactly the columns of data model section 2.6 (`identifier`, `created_at_utc`, `job_name`, `started_at_utc`, `finished_at_utc`, `status`, `processed_count`, `failed_count`, `summary`, `error_text`, `host_name`). `host_name` is `Environment.MachineName`; `summary` is cut to 1,000 characters and `error_text` to 60,000. It uses no entity class (the entity belongs to workstream DAT and the table is created by its migration `LaunchSiteOperations`).
4. `Running/IJobLock.cs` and `Running/MySqlJobLock.cs`: `Task<IAsyncDisposable?> TryAcquireAsync(string jobName, CancellationToken cancellationToken)` opens a dedicated connection, runs `SELECT GET_LOCK(@name, 0)`, and returns a handle that runs `RELEASE_LOCK` and closes the connection on dispose, or `null` when the lock is held. Lock name: `<database name>:job:<jobName>`; when that is longer than 64 characters (the MySQL limit) use `job:` followed by the first 60 hexadecimal characters of its SHA-256 hash. The database name is part of the lock name because named locks are server-wide and staging shares the production MySQL server (section 9.2).
5. `Running/JobRunOutcome.cs`: `public sealed record JobRunOutcome(string JobName, string Status, long JobRunIdentifier, TimeSpan Duration, JobResult? Result, Exception? Exception)`.
6. `Running/JobRunner.cs` (singleton; receives `IServiceScopeFactory`, `IJobRunRecorder`, `IJobLock`, `TimeProvider`, `ILogger<JobRunner>`): `Task<JobRunOutcome> RunOnceAsync(string jobName, Func<IServiceProvider, IBackgroundJob> resolveJob, JobScheduleOptions schedule, CancellationToken cancellationToken)`:
   1. Try the lock. When held: log at `Information`, `RecordSkippedAsync`, return status `Skipped`.
   2. Read the previous success, insert the `Running` row, open a logging scope with `jobName` and `jobRunIdentifier`, log the start.
   3. Create a service scope, resolve the job, call `ExecuteAsync(new JobContext(…), token)` with a token that is cancelled after `TimeoutSeconds` or when the host stops.
   4. Success: complete the row as `Succeeded` with counts and summary; log duration, processed and failed; reset the failure counter of this job.
   5. Exception or time limit: complete the row as `Failed` with the exception text (time limit: "timed out after <n> seconds"); log at `Error` with the exception (this reaches Sentry through the logging provider); increase the in-memory consecutive failure counter of this job and, when it reaches 3 or more, log at `Critical` "Job <name> failed <n> times in a row". Never rethrow, except `OperationCanceledException` caused by host shutdown, in which case the row is completed as `Failed` with "cancelled by shutdown" using a fresh 5-second token.
   6. A failure of the recorder itself is logged at `Error` and does not prevent the job from running or the lock from being released.
   Record the metrics `virtualeconomyindex.job.duration` (histogram, seconds) and `virtualeconomyindex.job.runs` (counter) on `Telemetry.Meter` with the tags `job.name` and `job.status`.
7. `Running/JobRunnerServiceCollectionExtensions.cs`: `AddJobRunner(this IServiceCollection services)` registering the three services. No module calls it; FND-017 calls it from the Worker host services.
8. Unit tests (`JobRunnerTests`, fake recorder, fake lock, `FakeTimeProvider`): success path writes start and completion with counts; a throwing job gives `Failed`, does not throw, and the third consecutive failure logs `Critical` (capture with a list logger); a success resets the counter; a held lock gives `Skipped` and never resolves the job; a job that ignores time gives `Failed` with the time-limit text after `TimeoutSeconds`; `PreviousSuccessStartedAtUtc` is passed into `JobContext`; a throwing recorder does not stop the job.
9. Integration tests (trait `Category=Integration`, a Testcontainers `mysql:8.4` fixture in this test folder that creates `job_runs` with a `CREATE TABLE` statement copied from data model section 2.6): `MySqlJobRunRecorderTests` (start, complete, skipped, previous success); `MySqlJobLockTests` (a second acquire while held returns `null`; after dispose it succeeds; the same job name in a second database on the same server is not blocked; a 90-character job name still locks).

**Acceptance.**
- [ ] The SQL in `MySqlJobRunRecorder` names exactly the columns listed in step 3.
- [ ] The tests of steps 8 and 9 pass.
- [ ] `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Timers, job discovery, `Program.cs`, `--run-job` (FND-017). The `JobRun` entity, its configuration and migration (workstream DAT). Pruning `job_runs` (`DataRetentionJob`, workstream ING).

### FND-017 Job scheduler and Worker host

- Phase: 0
- Size: L
- Model: senior
- Provides: contract:JobScheduler
- Depends on: FND-016
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Worker/Program.cs`, `site/src/VirtualEconomyIndex.Worker/appsettings.json`, `site/src/VirtualEconomyIndex.Worker/appsettings.Development.json`, `site/src/VirtualEconomyIndex.Worker/Properties/launchSettings.json`, `site/src/VirtualEconomyIndex.Worker/Scheduling/Hosting/`, `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Hosting/`
- Read first: `docs/06-architecture.md` sections 2.3 (background job), 3.8 (worker heartbeat), 4.1 and 9.1; `docs/01-decisions.md` TECH-4 and REPO-3; this file, "Conventions for every FND task" and task FND-006

**Goal.** The Worker host: it discovers every registered job, refuses to start when a job has no configuration, runs one `PeriodicTimer` loop per job, writes a heartbeat file, and can run a single job from the command line. `Program.cs` is written once.

**Steps.**
1. `Scheduling/Hosting/JobRegistry.cs` (singleton): `IReadOnlyList<string> JobNames` and `IBackgroundJob Resolve(IServiceProvider scopedServices, string jobName)`. Built at start inside one scope from every `IBackgroundJob` service and every job returned by every `IBackgroundJobSource.CreateJobs()`. `Resolve` looks the job up again by `Name` inside the given scope. Names are compared ordinally; a duplicate name throws `JobConfigurationException` naming both types.
2. `Scheduling/Hosting/SchedulingOptions.cs`, section `Scheduling`: `Enabled` (default true), `TickSeconds` (default 1, range 1 to 60), `HeartbeatFilePath` (default empty, meaning `Path.Combine(Path.GetTempPath(), "worker-heartbeat")`, which is `/tmp/worker-heartbeat` in the container), `HeartbeatIntervalSeconds` (default 30). Defaults are written in `appsettings.json`.
3. `Scheduling/Hosting/JobScheduler.cs` (`BackgroundService`): `StartAsync` builds the registry and calls `JobScheduleReader.Read` for every job name **before** any loop starts; any `JobConfigurationException` is logged at `Critical` and rethrown, so the worker stops at start with the job name in the message (section 2.3). `ExecuteAsync` starts one loop per job whose schedule has `Enabled` true (disabled jobs are logged once). Each loop owns a `PeriodicTimer(TimeSpan.FromSeconds(TickSeconds), timeProvider)`; on each tick, when `nowUtc >= schedule.GetNextRunUtc(…)`, it awaits `JobRunner.RunOnceAsync`; because the loop awaits the run, the next tick waits and a job never overlaps itself. The schedule is read again before each run, so a changed interval or `Enabled` flag in configuration applies without a restart. An unexpected exception in a loop is logged at `Critical` and the loop continues after one tick. With `Scheduling:Enabled` false no loop starts.
4. `Scheduling/Hosting/WorkerHeartbeatService.cs` (`BackgroundService`): every `HeartbeatIntervalSeconds` writes the current time (ISO 8601, `Z`) to the heartbeat file, replacing its content. A write failure is logged at `Warning` once per minute.
5. `Scheduling/Hosting/RunJobHostCommand.cs` (`IHostCommand`, `Name` `run-job`): the first argument is the job name. It runs the job once through `JobRunner` whatever its `Enabled` flag says and returns 0 for `Succeeded`, 1 for `Failed`, 2 for `Skipped` (lock held), 3 for an unknown name (it then prints the known names) or a missing argument.
6. `Scheduling/Hosting/WorkerHostServiceCollectionExtensions.cs`: `AddWorkerHostServices(this IServiceCollection services, IConfiguration configuration)` binds `SchedulingOptions`, calls `AddJobRunner()`, registers `JobRegistry`, the two hosted services and `RunJobHostCommand`.
7. `Program.cs`, complete:
   ```csharp
   var builder = Host.CreateApplicationBuilder(args);
   builder.Services.AddWorkerHostServices(builder.Configuration);
   builder.AddVirtualEconomyIndexHostDefaults("worker");

   var host = builder.Build();
   host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup")
       .LogInformation("{ModuleSummary}", host.Services.GetRequiredService<ModuleCatalogue>().Describe());
   var exitCode = await HostCommandRunner.TryRunAsync(host, args);
   if (exitCode is not null) { return exitCode.Value; }
   await host.RunAsync();
   return 0;
   ```
8. `appsettings.json`: the `Scheduling` section with its defaults. `appsettings.Development.json`: the development connection string. `Properties/launchSettings.json`: one profile with `DOTNET_ENVIRONMENT` `Development`.
9. Tests in `site/tests/VirtualEconomyIndex.Worker.Tests/Scheduling/Hosting/` with `FakeTimeProvider`, a fake `IJobRunRecorder` and a fake `IJobLock`: `JobRegistryTests` (jobs from services and from a source; duplicate name throws); `JobSchedulerTests` (a job without a `Jobs:<Name>` section makes `StartAsync` throw with the job name; an interval job with `StartupDelaySeconds` 10 and `IntervalSeconds` 60 runs at 10 seconds, 70 seconds and 130 seconds of fake time; a job that takes 90 seconds with an interval of 60 runs again immediately after it ends and never twice at once; a disabled job never runs; a daily job at `03:00` runs once when the fake clock passes 03:00 and not at start; with `RunAtStartup` true it also runs after the startup delay; changing `IntervalSeconds` in an in-memory configuration with reload applies to the next run); `WorkerHeartbeatServiceTests` (file content changes after 30 seconds of fake time; path from options); `RunJobHostCommandTests` (the four exit codes; a disabled job still runs).
10. Verify by hand against the database of FND-008: `dotnet run --project site/src/VirtualEconomyIndex.Worker -- --migrate` exits 0 and creates the migrations history table; `dotnet run --project site/src/VirtualEconomyIndex.Worker` starts with zero jobs, logs the module summary and writes the heartbeat file; `-- --run-job NoSuchJob` exits 3.

**Acceptance.**
- [ ] `Program.cs` equals step 7 apart from `using` lines.
- [ ] The three results of step 10 are in the completion note.
- [ ] The tests of step 9 pass; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Any real job and its configuration fragment (workstreams ING, ACC, GRO). `--seed-sample-data` (workstream DAT). The container health check that reads the heartbeat file (workstream OPS).

### FND-018 Tailwind standalone build hook

- Phase: 0
- Size: M
- Model: senior
- Provides: none
- Depends on: FND-017
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/VirtualEconomyIndex.Web.csproj`, `site/build/tailwind-checksums.txt`, `site/build/README.md`
- Read first: `docs/09-interface-design-system.md` section 9.1 (the "Build" paragraph only); `docs/06-architecture.md` section 9.1 (last sentence); `docs/01-decisions.md` TECH-5 and TECH-6

**Goal.** Building the Web project runs the Tailwind CSS 4 standalone binary, with no Node.js anywhere (TECH-5). Workstream DES then only adds style files and its own generator targets around this one target.

**Steps.**
1. In `VirtualEconomyIndex.Web.csproj` add the property `TailwindToolsDirectory` = `$(MSBuildThisFileDirectory)../../.tools/tailwindcss/$(TailwindVersion)/` (that is `site/.tools/…`, ignored by git) and `TailwindAssetName`, chosen from the build machine: `tailwindcss-linux-x64`, `tailwindcss-linux-arm64`, `tailwindcss-linux-x64-musl`, `tailwindcss-linux-arm64-musl` (when `/etc/alpine-release` exists), `tailwindcss-macos-x64`, `tailwindcss-macos-arm64`, `tailwindcss-windows-x64.exe`. Verify the asset names on the release page of the pinned version.
2. Create `site/build/tailwind-checksums.txt` with one line `<sha256>  <asset name>` per asset of step 1, copied from the checksum file published with that release.
3. Target `DownloadTailwindBinary`: skipped when the binary exists; otherwise `DownloadFile` from `https://github.com/tailwindlabs/tailwindcss/releases/download/v$(TailwindVersion)/$(TailwindAssetName)` into the tools directory, check its SHA-256 with `VerifyFileHash` against the line in the checksum file (a mismatch deletes the file and fails the build with "Tailwind binary checksum mismatch"), and `chmod +x` on non-Windows machines.
4. Target `BuildTailwindStyleSheet`, `DependsOnTargets="DownloadTailwindBinary"`, with `Condition="Exists('Styles/site.css')"` (the entry file is created by DES-001; until then the target is skipped and prints the message "Styles/site.css not found; style sheet build skipped"). It runs exactly `"$(TailwindBinaryPath)" --input Styles/site.css --output wwwroot/styles/site.css --minify` from the project directory. `Inputs` are `Styles/**/*.css`, `Pages/**/*.cshtml`, `Components/**/*.cshtml` and `Components/**/*.cs`; `Outputs` is `wwwroot/styles/site.css`, so an unchanged tree does not rebuild the file.
5. The output must be part of the same build and publish that created it. Static web assets are collected from `wwwroot/` when the project is evaluated, so a file created during the build is missed on a clean clone. Run the target before the static web assets are resolved (verify the target name, expected `ResolveProjectStaticWebAssets`, in `Microsoft.NET.Sdk.StaticWebAssets.targets` of the installed SDK) and, inside the target after the `Exec`, add `wwwroot/styles/site.css` to the `Content` items when it is not already there.
6. Keep the target in the project file itself, named exactly `BuildTailwindStyleSheet`: DES-001 looks for it there and attaches `BeforeTargets="BuildTailwindStyleSheet"` and `AfterTargets="BuildTailwindStyleSheet"` targets.
7. `site/build/README.md` (at most 25 lines): how to move to a new Tailwind version (change `TailwindVersion` in `Directory.Build.props`, replace the checksum lines), where the binary is cached, and that continuous integration caches `site/.tools/`.
8. Test by hand, then remove the probe: create `Styles/site.css` containing `@import "tailwindcss";`, run `git clean -xfd site/src/VirtualEconomyIndex.Web/wwwroot site/.tools`, then `dotnet publish site/src/VirtualEconomyIndex.Web -c Release -o /tmp/web-publish`; `/tmp/web-publish/wwwroot/styles/site.css` exists and is minified. Delete `Styles/site.css` and `wwwroot/styles/` again (both belong to workstream DES).

**Acceptance.**
- [ ] With no `Styles/site.css`, `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` passes and prints the skip message once.
- [ ] The result of step 8 is in the completion note, with the binary's version output.
- [ ] Changing one character of a checksum line makes the build fail with the mismatch message after the cached binary is deleted (try it, then revert).
- [ ] `git status` shows no file under `site/.tools/`, `Styles/` or `wwwroot/`.

**Out of scope.** `Styles/site.css`, tokens, the generated component index, the 30 KB budget check (DES-001). Hashing the file name (the layout appends a version, DES-008).

### FND-019 Sample feature module: build information

- Phase: 0
- Size: S
- Model: standard
- Provides: contract:BuildInformation
- Depends on: FND-018
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Web/Features/BuildInformation/`, `site/src/VirtualEconomyIndex.Web/Configuration/Web.BuildInformation.json`, `site/tests/VirtualEconomyIndex.Web.Tests/Features/BuildInformation/`
- Read first: `docs/06-architecture.md` sections 2.2, 2.3 (feature module, discovery) and 8 (first paragraph); `docs/01-decisions.md` REPO-3 and TECH-13

**Goal.** A small, real feature built exactly the way every later feature is built: its own folder, options from its own fragment, a service-collection extension, a module, an endpoint module and tests, with no edit to any shared file. Other agents copy this folder as their pattern. The endpoint also lets the deploy script see which build is running.

**Steps.**
1. `BuildInformationOptions.cs`, section `BuildInformation`: `[Required] string ServiceName`, `bool Enabled`. `Configuration/Web.BuildInformation.json`: `{ "BuildInformation": { "ServiceName": "web", "Enabled": true } }`.
2. `BuildInformationResponse.cs`: `public sealed record BuildInformationResponse(string ServiceName, string Version, string SourceCommit, string EnvironmentName, DateTime StartedAtUtc)`.
3. `IBuildInformationProvider.cs` and `BuildInformationProvider.cs` (singleton; receives `IOptions<BuildInformationOptions>`, `IHostEnvironment`, `TimeProvider`): `Version` is the entry assembly's informational version; `SourceCommit` is the environment variable `SOURCE_COMMIT` or `unknown`; `StartedAtUtc` is taken from the time provider when the singleton is created.
4. `BuildInformationServiceCollectionExtensions.cs`: `public static IServiceCollection AddBuildInformation(this IServiceCollection services, IConfiguration configuration)` binds the options with `ValidateDataAnnotations().ValidateOnStart()` and registers the provider.
5. `BuildInformationModule.cs`: a class that implements `IFeatureModule` (its `Register` calls `services.AddBuildInformation(configuration)`) and `IEndpointModule` (its `MapEndpoints` maps `GET /health/version`, which answers 200 with the response as JSON and `Cache-Control: private, no-store`, or 404 when `Enabled` is false; rate limiting disabled).
6. `README.md` in the feature folder, at most 30 lines, titled "Pattern: one feature, one folder": the file list above with one line each, the rule that nothing outside the folder, its fragment and its test folder is edited, and the three test kinds below.
7. Tests in `site/tests/VirtualEconomyIndex.Web.Tests/Features/BuildInformation/`: `BuildInformationProviderTests` (unit, `FakeTimeProvider`, environment variable set and unset); `BuildInformationOptionsTests` (an empty `ServiceName` fails at start); `BuildInformationEndpointTests` (`WebApplicationFactory<Program>`: 200 with `serviceName` `web`; with `BuildInformation:Enabled` false it is 404; no `Set-Cookie`).

**Acceptance.**
- [ ] `git diff --stat` for this task lists only files under the three owned paths and the completion note.
- [ ] `curl -s http://localhost:5080/health/version` prints JSON with the five properties.
- [ ] The tests pass; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** The same endpoint on the Api host (workstream API copies the pattern if it wants one). A sample background job (the job shape is fixed by FND-006 and described in the rules of `docs/tasks/ING-ingestion-and-calculation.md`).

### FND-020 End-to-end test harness

- Phase: 0
- Size: M
- Model: standard
- Provides: contract:SiteFixture
- Depends on: FND-019
- Locks: none
- Owned paths: `site/tests/VirtualEconomyIndex.EndToEnd/Shared/`, `site/tests/VirtualEconomyIndex.EndToEnd/Smoke/`, `site/tests/VirtualEconomyIndex.EndToEnd/SkeletonTests.cs`
- Read first: `docs/06-architecture.md` section 12; `docs/01-decisions.md` TECH-2 and TECH-8; this file, "Conventions for every FND task"

**Goal.** A Playwright fixture that starts the real Web host and one browser, so every page task adds only its own test class, plus the first smoke test.

**Steps.**
1. `Shared/SiteFixture.cs` (namespace `VirtualEconomyIndex.EndToEnd.Shared`, `public sealed class SiteFixture : IAsyncLifetime`): `Uri BaseAddress`. When the environment variable `END_TO_END_BASE_ADDRESS` is set, use it and start nothing. Otherwise find the `site/` folder by walking up to `VirtualEconomyIndex.slnx`, start `dotnet run --project src/VirtualEconomyIndex.Web --no-build --no-launch-profile --urls http://127.0.0.1:5198` with `ASPNETCORE_ENVIRONMENT=Development`, forward the process output to the test output, wait until `GET /health/live` answers 200 (limit 60 seconds, otherwise fail with the captured output), and stop the whole process tree on dispose.
2. The fixture also owns one Playwright instance and one Chromium `IBrowser` (headless), and offers `Task<IPage> NewPageAsync(bool javaScriptEnabled = true)`, which creates a new browser context with `JavaScriptEnabled` set, base URL `BaseAddress`, locale `en-US` and viewport 1280 by 900. When Chromium is not installed, initialisation fails with the message "Run: pwsh site/tests/VirtualEconomyIndex.EndToEnd/bin/Debug/net10.0/playwright.ps1 install --with-deps chromium".
3. `Shared/SiteCollection.cs`: `[CollectionDefinition(Name)]`, `ICollectionFixture<SiteFixture>`, `public const string Name = "Site"`.
4. `Smoke/HealthSmokeTests.cs`, `[Collection(SiteCollection.Name)]`, `[Trait("Category", "EndToEnd")]`: opening `/health/live` shows the text `live`; the same with JavaScript disabled; the response of `/health/version` has no `Set-Cookie` header and has the header `Content-Security-Policy`.
5. Delete `SkeletonTests.cs` from this project (the smoke tests replace it) and make sure `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` still exits 0 when this project has no matching test (if the runner reports an error for zero tests, keep one untagged test `ProjectLoads` in `Shared/ProjectLoadsTests.cs` instead).

**Acceptance.**
- [ ] After `dotnet build site/VirtualEconomyIndex.slnx` and the install command of step 2, `dotnet test site/tests/VirtualEconomyIndex.EndToEnd` passes and stops the site process (no process listens on port 5198 afterwards).
- [ ] With `END_TO_END_BASE_ADDRESS=http://127.0.0.1:5080` and the site started by hand, the tests pass without starting a second process.
- [ ] `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` starts no browser.

**Out of scope.** The style guide fixture, screenshot comparison and the accessibility scan (DES-011). Page smoke tests (each page task). A database for end-to-end tests (FND-023 provides one in continuous integration).

### FND-021 Owned-path check script

- Phase: 0
- Size: M
- Model: senior
- Provides: none
- Depends on: FND-020
- Locks: infrastructure
- Owned paths: `.github/scripts/check_owned_paths.py`, `.github/scripts/tests/`
- Read first: `docs/tasks/README.md` (task format, field rules, completion note); `docs/01-decisions.md` REPO-2, REPO-4 and REPO-5

**Goal.** A script that fails a pull request for task X when it changes a file outside task X's owned paths. This is what makes parallel work safe: the rule is enforced by a machine, not by review.

**Steps.**
1. `.github/scripts/check_owned_paths.py`, Python 3 with the standard library only. Arguments: `--branch <name>`, `--base <git ref>`, `--repository-root <path>` (default `.`), and `--changed-file <path>` (repeatable; when given, git is not called, which is how the tests run).
2. Task identifier: the branch must match `^task/([A-Za-z]{3}-\d{3})-[a-z0-9-]+$` (REPO-2); the identifier is the group in upper case. Branches starting with `dependabot/`, `planning/` or `release/` skip the check with exit code 0 and the line "Owned-path check skipped for branch <name>". Any other branch name fails with "Branch name must be task/<task-id>-<short-name>".
3. Task lookup: read `docs/tasks/<CODE>-*.md` **from the base ref** (`git show <base>:<path>`, so a pull request cannot widen its own paths) and find the heading line starting with `### <TASK-ID> `. Read the following field lines up to the first blank line and take `- Owned paths:` and `- Locks:`. A missing file, heading or field fails with a message naming it.
4. Owned paths: every text between backticks on the `Owned paths` line. A path ending in `/` owns everything under it; a path containing `*` is matched with `fnmatch` on the whole path (`*` also crosses `/`); any other path owns exactly that file. The value `none` owns nothing.
5. Always allowed: `docs/tasks/done/<TASK-ID>.md`, and any file named `packages.lock.json` (lock files change with package references).
6. Changed files: `git diff --name-only --no-renames <merge base of base and HEAD>..HEAD` (added, changed and deleted files all count).
7. Lock rules: a changed `site/Directory.Packages.props` requires `packages` in the `Locks` field; an added file under `site/src/VirtualEconomyIndex.Data/Migrations/` requires `schema`; a changed file under `.github/workflows/` requires `infrastructure`. The completion note `docs/tasks/done/<TASK-ID>.md` must be among the changed files; otherwise fail with "Completion note docs/tasks/done/<TASK-ID>.md is missing".
8. Output: on failure print one line per offending file, `<path> is not inside the owned paths of <TASK-ID>`, then the owned paths, and exit 1. On success print "Owned-path check passed for <TASK-ID>: <n> files" and exit 0.
9. `.github/scripts/tests/test_check_owned_paths.py` (`unittest`, run with `python3 -m unittest discover -s .github/scripts/tests`), using a temporary directory with a small `docs/tasks/XYZ-sample.md` and the `--changed-file` argument plus an injected reader for the task file: folder path, exact file, `*` pattern, `none`, completion note allowed and required, lock file allowed, each of the three lock rules, bad branch name, skipped branch prefixes, unknown task, a file of another task rejected, a path that only shares a prefix (`site/src/AB/x` against owned `site/src/A/`) rejected.

**Acceptance.**
- [ ] `python3 -m unittest discover -s .github/scripts/tests` passes with at least 14 tests.
- [ ] `python3 .github/scripts/check_owned_paths.py --branch task/fnd-021-owned-path-check --base origin/main` passes on this task's own branch.
- [ ] The script imports nothing outside the Python standard library.

**Out of scope.** The workflow that calls the script (FND-023). Checking that two open pull requests do not hold the same lock (the runbook `docs/12-agent-runbook.md` handles locks).

### FND-022 Pull request template, Dependabot and secret scan configuration

- Phase: 0
- Size: S
- Model: standard
- Provides: none
- Depends on: FND-021
- Locks: infrastructure
- Owned paths: `.github/pull_request_template.md`, `.github/dependabot.yml`, `.github/gitleaks.toml`
- Read first: `docs/tasks/README.md` (completion note); `docs/06-architecture.md` section 11 (rows "Leaked secrets" and "Supply chain"); `docs/01-decisions.md` REPO-2, TECH-8 and TECH-13

**Goal.** Every pull request states its task and its checks in the same form, dependency updates arrive weekly, and the secret scan has a configuration that knows the repository's harmless development values.

**Steps.**
1. `.github/pull_request_template.md` with these parts: a first line `Task: <TASK-ID> <title>`; "What changed" (three lines at most); a checklist: `- [ ] Branch is task/<task-id>-<short-name> and holds one task`, `- [ ] Only files inside the task's owned paths changed`, `- [ ] docs/tasks/done/<TASK-ID>.md added`, `- [ ] dotnet build site/VirtualEconomyIndex.slnx -warnaserror passes`, `- [ ] dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd" passes`, `- [ ] End-to-end tests run (only for tasks that change pages)`, `- [ ] No abbreviated identifiers (TECH-14); no secret in any file (TECH-13)`, `- [ ] Locks held: none | schema | packages | infrastructure`; "Deviations from the task"; "Verify items confirmed".
2. `.github/dependabot.yml`, version 2, weekly on Monday, at most 5 open pull requests per ecosystem, commit message prefix `dependencies`: `nuget` for directory `/site`; `github-actions` for `/`; `docker` for `/infrastructure` and `/infrastructure/docker` (the folders workstream OPS fills). Group minor and patch updates of `Microsoft.*` packages into one pull request named `microsoft`.
3. `.github/gitleaks.toml`: `[extend] useDefault = true` and an allow list for exactly these harmless values and files: the strings `development-only` and `development-only-root`; the path `infrastructure/development.env.example`; files under `site/tests/**/Fixtures/`; `packages.lock.json`. Nothing else is allow-listed.

**Acceptance.**
- [ ] A new pull request shows the template.
- [ ] `docker run --rm -v "$PWD:/repository" ghcr.io/gitleaks/gitleaks:<pinned version> detect --source /repository --config /repository/.github/gitleaks.toml --no-banner` exits 0 on the branch (record the pinned version for FND-023).
- [ ] `.github/dependabot.yml` passes GitHub's validation (the Dependabot tab of the repository shows no configuration error after merge; note it in the completion note).

**Out of scope.** The workflow (FND-023). Repository settings such as branch protection (the owner, OWN-001).

### FND-023 Pull request workflow

- Phase: 0
- Size: M
- Model: senior
- Provides: none
- Depends on: FND-022
- Locks: infrastructure
- Owned paths: `.github/workflows/site-pull-request.yaml`
- Read first: `docs/06-architecture.md` sections 9.4 (first table row), 11 (supply chain row) and 12 (commands and time budget); `docs/01-decisions.md` REPO-2, TECH-8 and HOST-5; this file, tasks FND-020 to FND-022

**Goal.** One workflow runs on every pull request and can be the required check: owned paths, formatting, build, unit and integration tests, end-to-end smoke tests and the secret scan, within the 10-minute budget of architecture section 12.

**Steps.**
1. `.github/workflows/site-pull-request.yaml`: name `site-pull-request`; trigger `pull_request` with no path filter (it always runs, so it can be required); `permissions: contents: read`; `concurrency` group `site-pull-request-${{ github.event.pull_request.number }}` with `cancel-in-progress: true`; every job has `timeout-minutes: 15`; every action is pinned to a full commit hash with the version in a comment.
2. Job `owned-paths` (`ubuntu-24.04`): checkout with `fetch-depth: 0`; `python3 -m unittest discover -s .github/scripts/tests`; `python3 .github/scripts/check_owned_paths.py --branch "${{ github.head_ref }}" --base "origin/${{ github.base_ref }}"`.
3. Job `build-and-test` (`ubuntu-24.04`): checkout; `actions/setup-dotnet` with `global-json-file: site/global.json`; cache `~/.nuget/packages` keyed on the hash of `site/**/packages.lock.json` and `site/.tools` keyed on `site/Directory.Build.props`; then, with the environment variable `CI=true`: `dotnet restore site/VirtualEconomyIndex.slnx --locked-mode`; `dotnet format site/VirtualEconomyIndex.slnx --verify-no-changes --no-restore`; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror --no-restore`; `dotnet test site/VirtualEconomyIndex.slnx --no-build --filter "Category!=Integration&Category!=EndToEnd"`; `dotnet test site/VirtualEconomyIndex.slnx --no-build --filter "Category=Integration"` (Testcontainers uses the runner's Docker). Upload `**/TestResults/` as an artifact when a step fails.
4. Job `end-to-end` (`ubuntu-24.04`, `container: mcr.microsoft.com/playwright/dotnet:v<version>-noble` where the version equals the `Microsoft.Playwright` version in `site/Directory.Packages.props`; a first step fails the job with a clear message when the two differ): service `mysql` with image `mysql:8.4` (the same patch as `infrastructure/compose.development.yaml`), database `virtualeconomyindex`, user `virtualeconomyindex`, password `development-only`, options `--local-infile=1` and a health check; environment `ConnectionStrings__VirtualEconomyIndex=Server=mysql;Port=3306;Database=virtualeconomyindex;User ID=virtualeconomyindex;Password=development-only;AllowLoadLocalInfile=true`. Steps: checkout; setup-dotnet; restore; build; `dotnet run --no-build --project site/src/VirtualEconomyIndex.Worker -- --migrate`; when `grep -rqs '"seed-sample-data"' site/src` finds the command, `dotnet run --no-build --project site/src/VirtualEconomyIndex.Worker -- --seed-sample-data` (the command is added later by workstream DAT; without the guard the worker would start and never exit); `dotnet test site/tests/VirtualEconomyIndex.EndToEnd --no-build --filter "Category=EndToEnd"`. Upload `TestResults/` when a step fails.
5. Job `secret-scan` (`ubuntu-24.04`): checkout with `fetch-depth: 0`; run the pinned gitleaks container of FND-022 with `detect --source . --config .github/gitleaks.toml --log-opts "origin/${{ github.base_ref }}..HEAD" --redact`.
6. Job `site-pull-request` (the single required check): `needs` the four jobs, `if: always()`, and fails unless every needed job succeeded.
7. Open this task's own pull request and read the run: record the duration of each job in the completion note. When the total wall time is over 10 minutes, name the slowest step under "Follow-up needed"; do not remove a check.

**Acceptance.**
- [ ] The workflow run on this task's pull request is green, including `owned-paths`.
- [ ] A scratch pull request from a branch `task/fnd-023-probe` that edits `README.md` fails in `owned-paths` with the offending path in the log (close it without merging).
- [ ] A scratch commit with a wrongly indented C# file fails at the `dotnet format` step.
- [ ] The completion note tells the owner the exact check name to mark as required: `site-pull-request` (OWN-001 step 4).

**Out of scope.** Deploy workflows `site-web.yaml`, `site-api.yaml`, `site-worker.yaml` and `infrastructure.yaml` (workstream OPS). Visual regression runs (DES-011 adds its tests to the EndToEnd project; this workflow already runs them).

### FND-024 `CLAUDE.md` and local command reference

- Phase: 0
- Size: S
- Model: senior
- Provides: none
- Depends on: FND-023
- Locks: none
- Owned paths: `CLAUDE.md`, `site/README.md`
- Read first: `docs/01-decisions.md` in full; `docs/tasks/README.md` in full; `docs/06-architecture.md` sections 2.2, 2.3, 9.1 and 12; this file, "Conventions for every FND task"

**Goal.** `CLAUDE.md` holds the rules every coding agent must follow together with the real commands, which now exist and have been run. `site/README.md` is the local development reference.

**Steps.**
1. If `CLAUDE.md` exists, keep every rule in it and replace or add only the sections below; if it does not exist, create it. Keep it under 120 lines; it is read at the start of every task.
2. Section "Before you start": read `docs/01-decisions.md` and the task's "Read first" sections; work on the branch `task/<task-id>-<short-name>`; one task is one pull request (REPO-2).
3. Section "Hard rules", one line each: edit only the task's owned paths plus `docs/tasks/done/<TASK-ID>.md`, and stop and report when more seems necessary; never edit `Program.cs`, `appsettings.json`, the solution file, `VirtualEconomyIndexDbContext`, the shared layout or `Directory.Packages.props` unless the task owns it and holds the lock; features register themselves through `IFeatureModule` and `IEndpointModule`, jobs through `AddBackgroundJob<TJob>()`, configuration through `Configuration/<ProjectShortName>.<FeatureName>.json` (pattern: `site/src/VirtualEconomyIndex.Web/Features/BuildInformation/`); no abbreviated identifiers (TECH-14); every threshold, limit and interval is configuration (TECH-13); no secret in any file; never read or edit `arbitrage/` (REPO-1); tests never call a real marketplace; time comes from `TimeProvider`; interface text comes from resource files (TECH-12); public pages are complete without JavaScript and never set a cookie (TECH-2, HOST-2); a migration needs the `schema` lock and is never edited after merge (REPO-4).
4. Section "Commands", each copied from a command that was run in this task: restore, build (`dotnet build site/VirtualEconomyIndex.slnx -warnaserror`), format check (`dotnet format site/VirtualEconomyIndex.slnx --verify-no-changes`), unit and integration tests (`dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`), end-to-end tests with the browser install command, the owned-path check (`python3 .github/scripts/check_owned_paths.py --branch "$(git branch --show-current)" --base origin/main`), and the local database commands of step 6.
5. Section "Finishing a task": add the completion note in the format of `docs/tasks/README.md`; fill the pull request template; wait for the check `site-pull-request`.
6. `site/README.md`: the local commands of architecture section 9.1, each run once and corrected where the real behaviour differs: copy the environment example, start MySQL with Compose, `--migrate`, start Web (port 5080), Api (port 5081) and Worker, `--run-job <Name>`, stop and reset the database (`docker compose -f infrastructure/compose.development.yaml down -v`). State which commands do not exist yet and which workstream adds them (`--seed-sample-data`, workstream DAT). Add a table of the projects with one line each, taken from architecture section 2.1.
7. Run every command of `CLAUDE.md` and `site/README.md` from a clean clone and record the result of each in the completion note.

**Acceptance.**
- [ ] Every command in the two files was run and its result is listed in the completion note.
- [ ] `CLAUDE.md` has at most 120 lines and names the sample feature folder.
- [ ] No rule in `CLAUDE.md` contradicts `docs/01-decisions.md` (the completion note lists the decision identifier behind each hard rule).

**Out of scope.** `docs/11-parallel-work-plan.md` and `docs/12-agent-runbook.md` (planning documents). Deployment commands (the operations runbook of workstream OPS).

### FND-025 Skeleton verification

- Phase: 0
- Size: S
- Model: senior
- Provides: milestone:skeleton
- Depends on: FND-024
- Locks: none
- Owned paths: `docs/tasks/done/FND-025.md`
- Read first: `docs/tasks/README.md` (fixed milestones); `docs/06-architecture.md` sections 2, 9.1 and 12; `docs/tasks/DAT-data-platform.md` section "What the skeleton is assumed to provide"; `docs/tasks/ING-ingestion-and-calculation.md` section "Rules for every task in this file" (rules 2 and 3); this file in full

**Goal.** Proof, from a clean clone of `main`, that everything the other workstreams assume about the skeleton is true. Merging this task's completion note opens the parallel waves.

**Steps.**
1. Clone `main` into an empty folder. Run, in order, and record the exit code and duration of each: `dotnet restore site/VirtualEconomyIndex.slnx --locked-mode`; `dotnet format site/VirtualEconomyIndex.slnx --verify-no-changes`; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror`; `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"`; the Compose start of `site/README.md`; `dotnet run --project site/src/VirtualEconomyIndex.Worker -- --migrate`; start Web, Api and Worker and request `/health/live`, `/health/ready` and `/health/version` on Web and `/health/live`, `/health/ready` and `/openapi/v1.json` on Api; `dotnet test site/tests/VirtualEconomyIndex.EndToEnd`.
2. Check each line and tick it in the completion note:
   - The solution holds the fifteen projects; the architecture test passes.
   - `contract:IFeatureModule`, `contract:IEndpointModule`, `contract:ModuleDiscovery`, `contract:IBackgroundJob`, `contract:IBackgroundJobSource`, `contract:AddBackgroundJob`, `contract:ISitemapSectionProvider`, `contract:INavigationEntryProvider`, `contract:IHostCommand`, `contract:IPostMigrationStep`, `contract:DatabaseMigrator`, `contract:VirtualEconomyIndexDbContext`: each type exists at the path its task names.
   - The context has no `DbSet`, applies `ApplyConfigurationsFromAssembly` and the `snake_case` convention.
   - A probe fragment `Configuration/Worker.Probe.json` placed in the Worker project reaches `bin/` and is loaded (then delete it).
   - A probe job class registered with `AddBackgroundJob` from a probe module, with a `Jobs:<Name>` section, runs on its interval and writes a `job_runs` row when the table is created by hand from data model section 2.6; without its configuration section the worker stops at start naming the job (then delete the probe and drop the table).
   - `Program.cs` of the three hosts equals the text in FND-012, FND-015 and FND-017.
   - The Web build finds the target `BuildTailwindStyleSheet` and skips it without `Styles/site.css`.
   - The workflow `site-pull-request` is green on the latest merged pull request and the owner has marked it as required (ask the owner; record the answer).
   - `CLAUDE.md` and `site/README.md` commands match what was run in step 1.
3. Read the two "assumed to provide" sections named under "Read first". For every statement that is not true of the skeleton, write one line under "Follow-up needed" naming the file and the difference. Do not fix it in this task.
4. Write `docs/tasks/done/FND-025.md` with the table of step 1, the ticked list of step 2 and the findings of step 3. If any line of step 2 fails, do not open the pull request: report which FND task must be corrected first.

**Acceptance.**
- [ ] Every command of step 1 has exit code 0 in the completion note.
- [ ] Every line of step 2 is ticked.
- [ ] The pull request changes exactly one file, `docs/tasks/done/FND-025.md`.

**Out of scope.** Fixing a defect found here (a correction is made on the task that owns the file, in its own pull request). Deployment (workstream OPS).

### FND-026 Cache invalidation listener

- Phase: 1
- Size: M
- Model: senior
- Provides: contract:CacheInvalidationListener
- Depends on: milestone:skeleton, table:urls-indexation-search-content
- Locks: none
- Owned paths: `site/src/VirtualEconomyIndex.Data/Composition/CacheInvalidation/`, `site/src/VirtualEconomyIndex.Data/Configuration/Data.CacheInvalidation.json`, `site/src/VirtualEconomyIndex.Web/appsettings.json`, `site/src/VirtualEconomyIndex.Api/appsettings.json`, `site/tests/VirtualEconomyIndex.Data.Tests/Composition/CacheInvalidation/`
- Read first: `docs/06-architecture.md` sections 3.2, 3.3 and 3.4; `docs/07-data-model.md` section 2.6 (table `cache_invalidation_events` only); this file, "Conventions for every FND task"

**Goal.** The Web and Api hosts evict cached pages and cached queries within 15 seconds of a worker job writing a cache invalidation event (architecture section 3.4), so prices on pages follow the data.

**Steps.**
1. `CacheInvalidationOptions.cs`, section `CacheInvalidation`: `ListenerEnabled` (bool), `PollingIntervalSeconds` (int, 1 to 300), `MaximumEventsPerPoll` (int, 1 to 10000). `Configuration/Data.CacheInvalidation.json`: `ListenerEnabled` false, `PollingIntervalSeconds` 15, `MaximumEventsPerPoll` 2000. Add `"CacheInvalidation": { "ListenerEnabled": true }` to the `appsettings.json` of Web and of Api (the worker keeps the default false; it has no page cache).
2. `ICacheInvalidationEventReader.cs` and `CacheInvalidationEventReader.cs` (scoped): `Task<long> GetNewestIdentifierAsync(CancellationToken)` and `Task<IReadOnlyList<CacheInvalidationEventRow>> ReadAfterAsync(long identifier, int maximumCount, CancellationToken)`, with `record CacheInvalidationEventRow(long Identifier, string Tag)`. Parameterised SQL through the context (`context.Database.SqlQuery<…>`) on `cache_invalidation_events` ordered by `identifier`.
3. `CacheInvalidationListener.cs` (`BackgroundService`): at start remember the newest identifier (events written before start are ignored; the caches are empty). Every `PollingIntervalSeconds` (a `PeriodicTimer` on the injected `TimeProvider`): read the events after the remembered identifier; for each distinct tag call `HybridCache.RemoveByTagAsync(tag)` and, when an `IOutputCacheStore` is registered, `EvictByTagAsync(tag)`; then remember the highest identifier. An exception is logged at `Warning` and the loop continues; after 5 consecutive failures it logs at `Error` once. Log at `Debug` the count of events and distinct tags.
4. `CacheInvalidationServiceCollectionExtensions.cs` (`AddCacheInvalidationListener`) and `CacheInvalidationModule.cs`: bind the options; register the reader; register the hosted service only when `ListenerEnabled` is true.
5. Tests in `site/tests/VirtualEconomyIndex.Data.Tests/Composition/CacheInvalidation/`: unit tests with a fake reader, a fake `IOutputCacheStore`, a real in-memory `HybridCache` and `FakeTimeProvider` (events before start are ignored; two events with one tag evict once; a cached `HybridCache` entry tagged `item:42` is recomputed after an event with that tag; a failing reader does not stop the loop; with `ListenerEnabled` false no hosted service is registered). One integration test (trait `Category=Integration`, the shared MySQL fixture of workstream DAT if `site/tests/Shared/DatabaseFixture/` exists, otherwise a container fixture in this folder that applies the migrations): a row inserted into `cache_invalidation_events` is returned by `ReadAfterAsync`.

**Acceptance.**
- [ ] With Web running locally and the listener enabled, inserting a row with the tag `content` evicts a page cached with that tag within 15 seconds (after workstream SEO has delivered output cache policies; until then the unit tests are the proof and the completion note says so).
- [ ] The worker host registers no `CacheInvalidationListener`.
- [ ] The tests pass; `dotnet build site/VirtualEconomyIndex.slnx -warnaserror` and `dotnet test site/VirtualEconomyIndex.slnx --filter "Category!=EndToEnd"` pass.

**Out of scope.** Writing events (`contract:ICacheInvalidationEventWriter`, workstream ING). Purging the Cloudflare edge (`job:CacheInvalidationJob`, workstream ING). Deleting old events (`DataRetentionJob`). The `ICachedQuery` wrapper (workstream DAT).
