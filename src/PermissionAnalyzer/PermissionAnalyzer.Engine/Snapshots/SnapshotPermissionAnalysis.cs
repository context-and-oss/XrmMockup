using XrmMockup.PermissionAnalyzer.Core.Analysis;
using XrmMockup.PermissionAnalyzer.Core.Model;
using XrmMockup.PermissionAnalyzer.Engine.Snapshots;

namespace XrmMockup.PermissionAnalyzer;

/// <summary>Replays extracted facts without loading a compiler, project, CLI, or source file.</summary>
internal sealed class SnapshotPermissionAnalysis(AnalysisSnapshot snapshot) : PermissionAnalysis
{
    private readonly AnalysisBuilder source = AnalysisBuilder.Restore(snapshot.SourceRoot, snapshot.Graph);

    public override Manifest Analyze(PermissionScope scope, PermissionMetadata metadata)
    {
        if (scope is null) throw new ArgumentNullException(nameof(scope));
        if (metadata is null) throw new ArgumentNullException(nameof(metadata));
        // Source facts and the lookup catalog used to extract them stay frozen. Registration,
        // workflow and role data come from the current mockup; never reuse snapshot role coverage.
        var builder = source.WithMetadata(new PermissionMetadata
        {
            Lookups = snapshot.Graph.Lookups,
            PluginSteps = metadata.PluginSteps,
            Workflows = metadata.Workflows,
            RoleGovernedTables = metadata.RoleGovernedTables
        });
        EntryPointSelector selector;
        if (scope.PluginType is not null) selector = EntryPointSelector.TypedPlugin(scope);
        else
        {
            builder.AddOperation(scope.Message!, scope.Table!, scope.Columns);
            selector = EntryPointSelector.Operation(scope.Message!, scope.Table!);
        }
        var manifest = builder.Build(metadata.RoleGovernedTables, selector).WithDiagnostics(snapshot.Diagnostics);
        if (manifest.EntryPoints.Count == 0) throw new ArgumentException($"No registered entry point matches {scope}.", nameof(scope));
        return manifest;
    }
}
