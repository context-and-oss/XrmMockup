using XrmMockup.PermissionAnalyzer.Core.Analysis;
using XrmMockup.PermissionAnalyzer.Core.Model;
using XrmMockup.PermissionAnalyzer.Engine;
using XrmMockup.PermissionAnalyzer.Engine.Snapshots;

namespace XrmMockup.PermissionAnalyzer.Tests;

public sealed class SnapshotSdkTests
{
    [Fact]
    public void SharedContractsBelongToEngineAndKeepPublicNamespaces()
    {
        var engine = typeof(PermissionAnalysis).Assembly;
        Assert.Equal("XrmMockup.PermissionAnalyzer.Engine", engine.GetName().Name);
        Assert.Equal("XrmMockup.PermissionAnalyzer", typeof(PermissionAnalysis).Namespace);
        Assert.Equal("XrmMockup.PermissionAnalyzer.Core.Model", typeof(Manifest).Namespace);
        Assert.Same(engine, typeof(Manifest).Assembly);
        foreach (var type in new[] { typeof(AnalysisSnapshot), typeof(AnalysisProvenance), typeof(InputFingerprint),
            typeof(LoadedProject), typeof(ColumnDefinition), typeof(TableColumnCatalog) })
        {
            Assert.Same(engine, type.Assembly);
            Assert.Equal("XrmMockup.PermissionAnalyzer.Engine.Snapshots", type.Namespace);
            Assert.False(type.IsPublic);
        }
        Assert.Same(engine, typeof(AnalysisInputException).Assembly);
        Assert.Equal("XrmMockup.PermissionAnalyzer.Engine", typeof(AnalysisInputException).Namespace);
        Assert.False(typeof(AnalysisInputException).IsPublic);
        Assert.DoesNotContain(engine.GetTypes(), type => type.Namespace is { } ns
            && ns.StartsWith("XrmMockup.PermissionAnalyzer.Tool", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ReplaysAfterDeletingTheSnapshotAndNeverNeedsTheOriginalSource()
    {
        var analysis = await Load(new ManifestBuilder("/source/no-longer-present"));
        var metadata = new PermissionMetadata { RoleGovernedTables = ["account"] };
        var create = analysis.Analyze(PermissionScope.ForOperation("Create", "account"), metadata);
        var read = analysis.Analyze(PermissionScope.ForOperation("Retrieve", "account"), metadata);
        var createAgain = analysis.Analyze(PermissionScope.ForOperation("Create", "account"), metadata);
        Assert.Equal(Privilege.Create, Assert.Single(Assert.Single(create.EntryPoints).Requirements).Privilege);
        Assert.Equal(Privilege.Read, Assert.Single(Assert.Single(read.EntryPoints).Requirements).Privilege);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(create), System.Text.Json.JsonSerializer.Serialize(createAgain));
        Assert.DoesNotContain(typeof(PermissionAnalysis).Assembly.GetReferencedAssemblies(),
            a => a.Name!.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal)
                || a.Name == "XrmMockup.PermissionAnalyzer.Core" || a.Name == "XrmMockup.PermissionAnalyzer.Workspace");
    }

    [Fact]
    public async Task ReplayKeepsDiagnosticsAndUsesCurrentMockupRegistrations()
    {
        var diagnostic = new UnresolvedOperation("source compilation", [], "captured compilation failure", RunsAs.Caller,
            new RequirementSource(new SourceLocation("Missing.cs", 1, 1), []));
        var analysis = await Load(new ManifestBuilder("/source/no-longer-present"), [diagnostic]);
        var manifest = analysis.Analyze(PermissionScope.ForOperation("Create", "account"), new PermissionMetadata
        {
            RoleGovernedTables = ["account"],
            PluginSteps = [new PluginStepRegistration("Missing.Plugin", "Missing.Assembly", "Create", "account", 40, null)]
        });
        Assert.True(manifest.Incomplete);
        Assert.Contains(Assert.Single(manifest.EntryPoints).Unresolved, u => u.Reason == diagnostic.Reason);
        Assert.Contains(Assert.Single(manifest.EntryPoints).Unresolved, u => u.Reason.Contains("plugin", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("{\"kind\":\"report\",\"schemaVersion\":1}")]
    [InlineData("{\"kind\":\"xrmmockup-permissions-snapshot\",\"schemaVersion\":999}")]
    [InlineData("{\"kind\":\"xrmmockup-permissions-snapshot\",\"schemaVersion\":1,\"columnCatalog\":[],\"graph\":null}")]
    public void RejectsReportsUnsupportedSchemasAndIncompleteSnapshots(string json)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, json);
            Assert.Throws<InvalidDataException>(() => PermissionAnalysis.LoadSnapshot(path));
        }
        finally { File.Delete(path); }
    }

    private static async Task<PermissionAnalysis> Load(ManifestBuilder builder, IReadOnlyList<UnresolvedOperation>? diagnostics = null)
    {
        var path = Path.GetTempFileName();
        try
        {
            var snapshot = AnalysisSnapshot.Create(builder.Extracted(),
                new AnalysisProvenance("Plugin.csproj", Array.Empty<LoadedProject>(), [], "hash", []),
                diagnostics ?? [], null, "test", "/source/no-longer-present");
            await snapshot.SaveAsync(path, CancellationToken.None);
            return PermissionAnalysis.LoadSnapshot(path);
        }
        finally { File.Delete(path); }
    }
}
