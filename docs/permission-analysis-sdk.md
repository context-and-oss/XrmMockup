# Static permission checks in XrmMockup tests

Checks analyze source or replay a saved extraction snapshot, then compare required
privileges with the mockup's current roles.
They **do not execute business logic, mutate state or prove record-level access**.
Any granted depth counts; ownership, sharing and field-level security are not proved.
See [the design](design/permission-analyzer.md) for architecture and analysis boundaries.

## Setup

Reference `XrmMockup365`. There are two ways to obtain a reusable `PermissionAnalysis`:

| Input | Test host | Compiler/CLI needed while running tests? |
| --- | --- | --- |
| `PermissionAnalysis.LoadSnapshot(path)` | .NET Framework 4.6.2, 4.8, or .NET 10+ | No |
| `await PermissionAnalysis.LoadAsync(projectOrSolutionPath)` | .NET 10+ | .NET 10 SDK on `PATH`; no CLI installation |

No opt-in property, extra NuGet package, or special source import is required. NuGet
includes the shared SDK library as a `lib` asset on all engine frameworks. Repository
source tests reference Engine directly on all targets and Workspace on .NET 10,
because the internal project references are private to the owning NuGet package.
Source-analysis libraries are normal `lib/net10.0` assets, with dependencies resolved
by NuGet. The Workspace assembly is loaded on demand in the default load context.
Snapshot replay uses the SDK-free shared library and never loads Roslyn, resolves projects, invokes the
CLI, or reads the original source files.

### Generate a snapshot, then run tests on any supported framework

Run the .NET 10 CLI as a separate build/preparation step, on the same machine or in CI:

```bash
xrmmockup-permissions --solution path/to/Plugins.csproj --metadata path/to/Metadata \
  --no-roles --save-snapshot permissions.snapshot.json
```

This is a complete extracted graph, not a filtered permission report. Add the resulting
file to the test output (or download a trusted build artifact before running tests):

```xml
<ItemGroup>
  <Content Include="permissions.snapshot.json" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

Load it once in the fixture, including in a .NET Framework test process:

```csharp
using System;
using System.IO;
using DG.Tools.XrmMockup;
using XrmMockup.PermissionAnalyzer;
using XrmPluginCore.Enums;

fixture.PermissionAnalysis = PermissionAnalysis.LoadSnapshot(
    Path.Combine(AppContext.BaseDirectory, "permissions.snapshot.json"));

crm.CheckPermissions(
    fixture.PermissionAnalysis,
    PermissionSelector.Operation<Account>(EventOperation.Create, account => account.Name),
    SecurityRoles.XrmMockupTestAccessTeam)
    .ThrowIfFailed();
```

Snapshot roles are never substituted for current mockup roles or user/team assignments.
Source facts, request rules, and the lookup catalog used during extraction stay frozen;
check-time plugin/workflow registrations and roles come from the mockup. Regenerate the
snapshot when code or extraction metadata changes. Snapshot loading does not validate
that today's source matches the stored provenance hashes. Unsupported schema versions,
malformed snapshots, and ordinary JSON reports are rejected. Source diagnostics and
analysis incompleteness remain strict failures during permission checks.

The repository's `tests/PermissionSnapshot` build node generates one snapshot from the
checked-in plugin sources and metadata, then both `net48` and `net10.0` engine tests use
it. The existing project is a test-only .NET 10 executable using the same Workspace
capture/provenance pipeline and strict Engine snapshot writer as the CLI; focused engine
builds do not build the CLI, ASP.NET explorer, or npm frontend. A content fingerprint of
the helper/runtime assemblies, plugin assemblies and sources, metadata, and configuration
(including effective environment overrides) triggers regeneration when inputs change or
the artifact is missing, while unchanged builds reuse it. This is offline test preparation,
not live metadata regeneration or a separately packaged product.

### Analyze source directly in .NET 10+

```csharp
fixture.PermissionAnalysis = await PermissionAnalysis.LoadAsync(projectOrSolutionPath);
```

The loader uses `appsettings.json` beside the analyzed project/solution for rules,
metadata, exclusions, explicit entries and plugin projects, and loads project references.
The workspace is disposed after extraction. Source graphs are reused/re-extracted when
check-time lookup metadata changes; reload the analysis when source changes.

A .NET 10 host can analyze .NET Framework plugin projects: the framework of the analyzed
code does not have to match the analyzer host. Installing the SDK does not enable source
loading inside a .NET Framework test process: `LoadAsync` is compiled only into the
.NET 10+ library and is unavailable to Framework consumers. Use snapshot loading there instead.

The SDK uses normal .NET assembly loading and NuGet dependency resolution, including
Roslyn/MSBuild. Restore/build only trusted projects: MSBuild design-time loading can
execute tasks and generators.

For local package previews use `scripts/Pack-Local.ps1` after a solution build.

## Scope and roles

```csharp
PermissionSelector.Plugin<OrderPlugin>(); // Exact type and assembly; all registered steps.
PermissionSelector.Plugin<OrderPlugin>(EventOperation.Update, ExecutionStage.PostOperation);
PermissionSelector.Plugin<OrderPlugin>("custom_message", ExecutionStage.PostOperation);
PermissionSelector.Operation<Account>(EventOperation.Update, account => account.Name);

var result = crm.CheckPermissions(analysis, scope, SecurityRoles.RoleA, SecurityRoles.RoleB);
var forUser = crm.CheckPermissions(analysis, scope, user.ToEntityReference());
```

Entity/column names come from SDK logical-name attributes. Expressions must select direct
entity properties. Specified columns control Update filtering and lookup requirements;
metadata must match the environment. Omitted columns are unknown: filtered steps are included
and synthetic writes report unresolved lookup contents. A low-level
`PermissionScope.ForOperation` with an explicit empty column list means no columns.

Operations include direct privileges, registered synchronous/asynchronous steps and recursive
cascades. Missing plugin source and fired workflows whose bodies are not analyzed are incomplete.

Pass generated role GUIDs, not display names. Empty/unknown role IDs and invalid local users
are rejected. Roles and direct/team assignments are read anew for each check; old results remain
snapshots. Explicit role lists represent direct assignments. Explicit impersonating users use
their own roles, never the primary caller's. Unknown identities remain unchecked.

`CallerId` requires operation privileges on both identities, plus directly assigned delegation
on the application user; team roles contribute other privileges, not delegation. An unspecified
end-user identity cannot be covered by the primary caller. SYSTEM needs no role coverage.
Missing table/global privilege metadata is unverifiable, not a security exemption.

## Results

`result.Manifest`, `result.Coverage` and `result.Passed` expose the shared analyzer result.
`ThrowIfFailed()` throws `PermissionCheckException` with the result attached for missing
privileges **or incompleteness**: unresolved operations/lookup contents, unchecked identities,
unverifiable metadata, source loading/compilation errors or call/resolution-depth limits.
Diagnostics identify roles, identities and source locations.

There is no permissive SDK mode, suppression option, automatic CRUD check, runtime tracing,
live role lookup or role suggestion. CLI behavior and configuration are documented in the
[CLI reference](permission-analyzer-reference.md).
