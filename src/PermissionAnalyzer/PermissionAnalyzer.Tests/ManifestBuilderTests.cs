using System.Reflection;
using Microsoft.CodeAnalysis.CSharp;
using XrmMockup.PermissionAnalyzer.Core.Analysis;
using XrmMockup.PermissionAnalyzer.Core.Model;
using XrmMockup.PermissionAnalyzer.Engine.Snapshots;

namespace XrmMockup.PermissionAnalyzer.Tests;

public sealed class ManifestBuilderTests
{
    private const string LookupSource = """
        [EntityLogicalName("ctx_order")]
        public class Order : Entity {
            [AttributeLogicalName("ctx_customerid")]
            public EntityReference Customer => GetAttributeValue<EntityReference>("ctx_customerid");
        }
        class C {
            public void Run(IOrganizationService service, Order order) => service.Delete(order.Customer.LogicalName, order.Customer.Id);
        }
        """;

    private static PermissionMetadata Metadata(string target, IReadOnlyList<PluginStepRegistration>? steps = null,
        IReadOnlyList<WorkflowRegistration>? workflows = null) => new()
    {
        Lookups = [new LookupColumn("ctx_order", "ctx_customerid", [target])],
        PluginSteps = steps ?? [],
        Workflows = workflows
    };

    private static object Graph(AnalysisBuilder builder) => typeof(AnalysisBuilder)
        .GetField("_graph", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(builder)!;

    [Fact]
    public void SourceFacadeUsesCompositionAndEngineStateIsPrivateAndNonextensible()
    {
        Assert.Equal(1, AnalysisSnapshot.CurrentSchemaVersion);
        Assert.Equal(typeof(object), typeof(ManifestBuilder).BaseType);
        Assert.False(typeof(AnalysisBuilder).IsAssignableFrom(typeof(ManifestBuilder)));
        Assert.True(typeof(AnalysisBuilder).IsSealed);
        Assert.False(typeof(AnalysisBuilder).GetMethod(nameof(AnalysisBuilder.WithMetadata), [typeof(PermissionMetadata)])!.IsVirtual);
        Assert.All(typeof(AnalysisBuilder).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
            field => Assert.True(field.IsPrivate, field.Name));
        var owner = Assert.Single(typeof(ManifestBuilder).GetFields(BindingFlags.Instance | BindingFlags.NonPublic),
            field => field.FieldType == typeof(AnalysisBuilder));
        Assert.True(owner.IsPrivate);
        Assert.True(owner.IsInitOnly);
    }

    [Fact]
    public void LookupGraphIsReusedButExtractionHelpersAndEvaluationSetupAreIndependent()
    {
        var source = new ManifestBuilder(Analyze.Root);
        source.Add(Analyze.Compile(LookupSource));
        source.AddEntryMethods(["C.Run"]);
        var first = source.WithMetadata(Metadata("account"));
        var next = source.WithMetadata(new PermissionMetadata
        {
            Lookups = [new LookupColumn("CTX_ORDER", "CTX_CUSTOMERID", ["ACCOUNT"])]
        });
        Assert.Same(Graph(first), Graph(next));
        Assert.NotSame(Graph(first), Graph(source.ToAnalysis()));
        var helpers = source.ToAnalysis().ExtractionMetadata();
        var otherHelpers = source.ToAnalysis().ExtractionMetadata();
        Assert.NotSame(helpers.Rules, otherHelpers.Rules);
        Assert.NotSame(helpers.Lookups, otherHelpers.Lookups);
        first.AddOperation("Create", "task", []);
        Assert.Empty(next.Build(scope: EntryPointSelector.Operation("Create", "task")).EntryPoints);
        Assert.Equal(["account:Delete"], Assert.Single(next.Build(scope: EntryPointSelector.Methods(["C.Run"])).EntryPoints).Requirements());
        Assert.NotSame(Graph(first), Graph(source.WithMetadata(Metadata("contact"))));
    }

    [Theory]
    [InlineData("analyzed")]
    [InlineData("referenced")]
    [InlineData("plugin")]
    public void AddingCompilationAfterCacheUseReextractsAndPreservesSourceKinds(string kind)
    {
        var source = new ManifestBuilder(Analyze.Root);
        source.Add(Analyze.Compile(LookupSource));
        source.AddEntryMethods(["C.Run"]);
        var before = source.WithMetadata(Metadata("account"));
        var late = Analyze.Compile("""
            public class Late {
                [Microsoft.Azure.Functions.Worker.Function("Late")]
                public void Run([Microsoft.Azure.Functions.Worker.HttpTrigger] object request) {
                    var service = new Microsoft.PowerPlatform.Dataverse.Client.ServiceClient("AuthType=ClientSecret");
                    service.Delete("lead", Guid.Empty);
                }
                public void Unused(IOrganizationService service) => service.Delete("task", Guid.Empty);
            }
            """, "Late");
        Assert.True(kind switch
        {
            "analyzed" => source.Add(late),
            "referenced" => source.AddReferencedCode(late),
            _ => source.AddPluginCode(late)
        });
        var after = source.WithMetadata(Metadata("account"));
        Assert.NotSame(Graph(before), Graph(after));
        Assert.Same(Graph(after), Graph(source.WithMetadata(Metadata("account"))));
        Assert.DoesNotContain(before.Build().EntryPoints, e => e.Id == "function:Late/Late");
        Assert.Equal(kind != "plugin", after.Build().EntryPoints.Any(e => e.Id == "function:Late/Late"));
        Assert.Equal(["lead:Delete"], Assert.Single(after.Build(scope: EntryPointSelector.Function("Late")).EntryPoints).Requirements());
        Assert.Equal(kind == "analyzed", after.Build().Unreached.Any(e => e.Id.StartsWith("Late.Unused", StringComparison.Ordinal)));
        Assert.Equal(["contact:Delete"], Assert.Single(source.WithMetadata(Metadata("contact"))
            .Build(scope: EntryPointSelector.Methods(["C.Run"])).EntryPoints).Requirements());
        var replay = AnalysisBuilder.Restore(Analyze.Root, after.Extracted());
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(after.Build()), System.Text.Json.JsonSerializer.Serialize(replay.Build()));
    }

    [Fact]
    public void AddingOverlappingCompilationDoesNotMutatePreviouslySharedGraph()
    {
        var source = new ManifestBuilder(Analyze.Root);
        source.Add(Analyze.Compile("class C { public void Run(IOrganizationService s) => s.Delete(\"account\", Guid.Empty); }"));
        source.AddEntryMethods(["C.Run"]);
        var before = source.WithMetadata(new PermissionMetadata());
        Assert.Same(Graph(source.ToAnalysis()), Graph(before));
        source.Add(Analyze.Compile("class C { public void Run(IOrganizationService s) => s.Delete(\"contact\", Guid.Empty); }"));
        var after = source.WithMetadata(new PermissionMetadata());
        Assert.NotSame(Graph(before), Graph(after));
        var oldFacts = before.Extracted();
        var newFacts = after.Extracted();
        var oldNode = Assert.Single(oldFacts.Nodes, n => n.Id.StartsWith("C.Run", StringComparison.Ordinal));
        var newNode = Assert.Single(newFacts.Nodes, n => n.Id == oldNode.Id);
        Assert.NotSame(oldNode, newNode); // only mutable graph/node containers detach
        Assert.Same(oldNode.Accesses[0], newNode.Accesses[0]);
        Assert.All(oldFacts.Types, type => Assert.Same(type, Assert.Single(newFacts.Types, t => t.Id == type.Id)));
        Assert.Equal(["account:Delete"], Assert.Single(before.Build().EntryPoints).Requirements());
        Assert.Equal(["account:Delete", "contact:Delete"], Assert.Single(after.Build().EntryPoints).Requirements());
        Assert.Equal(["account:Delete", "contact:Delete"], Assert.Single(AnalysisBuilder.Restore(Analyze.Root, after.Extracted()).Build().EntryPoints).Requirements());
    }

    [Fact]
    public void CachedLookupGraphUsesLatestCatalogWorkflowEntryAndCheckTimeStepMetadata()
    {
        var source = new ManifestBuilder(Analyze.Root);
        source.Add(Analyze.Compile("""
            public class Plain : IPlugin {
                public void Execute(IServiceProvider provider) {
                    var service = (IOrganizationService)provider.GetService(typeof(IOrganizationService));
                    service.Delete("lead", Guid.Empty);
                }
            }
            class C { public void Run(IOrganizationService s) => s.Execute(new OrganizationRequest("ctx_api")); }
            """));
        var old = source.WithMetadata(Metadata("account")); // populate lookup-dependent cache before setup
        source.AddEntryMethods(["C.Run"]);
        source.AddPrivilegeCatalog([new PrivilegeDefinition("prvApi", Privilege.Read, ["contact"])],
            [new CustomApiDefinition("ctx_api", "prvApi")]);
        source.AddWorkflows([new WorkflowRegistration("Loaded workflow", "task", true, false, null, false, null)]);
        source.AddPluginSteps([new PluginStepRegistration("Plain", "Test", "Create", "account", 40, null)]);
        var current = source.WithMetadata(Metadata("account",
            steps: [new PluginStepRegistration("Plain", "Test", "Create", "contact", 40, null)]));
        Assert.Same(Graph(old), Graph(current));
        Assert.Equal(["contact:Read"], Assert.Single(current.Build(scope: EntryPointSelector.Methods(["C.Run"])).EntryPoints).Requirements());
        current.AddOperation("Create", "contact");
        Assert.Equal(["contact:Create", "lead:Delete"], Assert.Single(current.Build(scope: EntryPointSelector.Operation("Create", "contact")).EntryPoints).Requirements());
        current.AddOperation("Create", "account");
        Assert.Empty(Assert.Single(current.Build(scope: EntryPointSelector.Operation("Create", "account")).EntryPoints).Triggers);
        current.AddOperation("Create", "task", []);
        Assert.Contains(Assert.Single(current.Build(scope: EntryPointSelector.Operation("Create", "task")).EntryPoints).Unresolved,
            u => u.Reason.Contains("Loaded workflow", StringComparison.Ordinal));
        var disabled = source.WithMetadata(Metadata("account", workflows: []));
        disabled.AddOperation("Create", "task", []);
        Assert.Empty(Assert.Single(disabled.Build(scope: EntryPointSelector.Operation("Create", "task")).EntryPoints).Unresolved);
        Assert.Empty(old.UnmatchedEntryMethods());
        Assert.Empty(source.UnmatchedEntryMethods());
    }

    [Fact]
    public void RejectedOrCancelledCompilationDoesNotInvalidateCompletedExtraction()
    {
        var source = new ManifestBuilder(Analyze.Root);
        source.Add(Analyze.Compile(LookupSource));
        var before = source.WithMetadata(Metadata("account"));
        Assert.False(source.Add(CSharpCompilation.Create("NoSdk")));
        Assert.False(source.LastAddedHasUnboundCode);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => source.Add(Analyze.Compile("class Late { }"), cancellation.Token));
        Assert.Same(Graph(before), Graph(source.WithMetadata(Metadata("account"))));
    }
}
