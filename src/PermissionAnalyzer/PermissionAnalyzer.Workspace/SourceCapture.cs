using Microsoft.Extensions.Logging;
using XrmMockup.PermissionAnalyzer.Core.Analysis;
using XrmMockup.PermissionAnalyzer.Core.Model;
using XrmMockup.PermissionAnalyzer.Engine.Snapshots;
using XrmMockup.PermissionAnalyzer.Tool.Commands;
using XrmMockup.PermissionAnalyzer.Tool.Metadata;
using XrmMockup.PermissionAnalyzer.Tool.Options;

namespace XrmMockup.PermissionAnalyzer.Workspace;

/// <summary>Complete, unfiltered extraction shared by the CLI and the offline test helper.
/// Capture retains source diagnostics; it does not evaluate scopes or cache role coverage.</summary>
internal sealed record SourceCapture(ManifestBuilder Builder, IReadOnlyList<UnresolvedOperation> Diagnostics,
    IReadOnlyList<LoadedProject> Projects, IReadOnlyList<TableColumnCatalog> Columns)
{
    internal AnalysisSnapshot Snapshot(AnalysisSettings settings, PermissionsConfiguration permissions,
        IReadOnlyList<RoleDefinition>? roles, string version, string sourceRoot) =>
        AnalysisSnapshot.Create(Builder.Extracted(), AnalysisProvenanceCapture.Create(settings, permissions, Projects, noRoles: true),
            Diagnostics, roles, version, sourceRoot, Columns);

    internal static async Task<SourceCapture> LoadAsync(AnalysisSettings settings, PermissionsConfiguration permissions,
        ILoggerFactory loggerFactory, CancellationToken cancellationToken)
    {
        var root = Path.GetDirectoryName(settings.Target)!;
        var logger = loggerFactory.CreateLogger(typeof(SourceCapture));
        var metadata = settings.MetadataDirectory is { } directory ? LoadMetadataFile(directory, logger) : null;
        var builder = new ManifestBuilder(root, RuleSetup.Create(permissions), metadata?.Lookups);
        if (settings.MetadataDirectory is { } metadataDirectory)
            AddMetadata(builder, metadataDirectory, metadata?.PluginSteps ?? [], logger);
        builder.AddEntryMethods(permissions.EntryPoints);
        var projects = new List<LoadedProject>();
        var incomplete = await SourceLoader.AddAsync(builder, settings, loggerFactory, cancellationToken,
            collectIncompleteSource: true, projects: projects);
        return new(builder, incomplete, projects, metadata?.ColumnCatalog ?? []);
    }

    private static MetadataFileContents LoadMetadataFile(string metadataDirectory, ILogger logger)
    {
        var contents = MetadataFileLoader.Load(metadataDirectory);
        logger.LogInformation("Loaded {Count} lookup columns from {Directory}", contents.Lookups.Count, metadataDirectory);
        logger.LogInformation("Loaded {Count} plugin steps from {Directory}", contents.PluginSteps.Count, metadataDirectory);
        return contents;
    }

    /// <summary>
    /// The plugin steps, and the workflows and the privilege catalog of the metadata folder.
    /// </summary>
    private static void AddMetadata(ManifestBuilder builder, string metadataDirectory, IReadOnlyList<PluginStepRegistration> steps, ILogger logger)
    {
        builder.AddPluginSteps(steps);

        var workflows = WorkflowLoader.Load(metadataDirectory);
        logger.LogInformation("Loaded {Count} workflows that run on a table from {Directory}", workflows.Count, metadataDirectory);
        builder.AddWorkflows(workflows);

        if (PrivilegeCatalogLoader.Load(metadataDirectory) is var (privileges, customApis))
        {
            logger.LogInformation("Loaded {Count} privileges and {CustomApis} custom APIs from {File}", privileges.Count, customApis.Count, PrivilegeCatalogLoader.FileName);
            builder.AddPrivilegeCatalog(privileges, customApis);
        }
        else
        {
            logger.LogWarning("No {File} in {Directory}, so execute privileges set by name can't be looked up. Regenerate the metadata to add it", PrivilegeCatalogLoader.FileName, metadataDirectory);
        }
    }
}
