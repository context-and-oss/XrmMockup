using Microsoft.CodeAnalysis;
using XrmMockup.PermissionAnalyzer.Core.Discovery;
using XrmMockup.PermissionAnalyzer.Core.Extraction;
using XrmMockup.PermissionAnalyzer.Core.Graph;
using XrmMockup.PermissionAnalyzer.Core.Model;

namespace XrmMockup.PermissionAnalyzer.Core.Analysis;

/// <summary>Extracts Roslyn compilations into the framework-independent analysis engine.</summary>
public sealed class ManifestBuilder
{
    private readonly AnalysisBuilder _analysis;
    private readonly string _rootDirectory;
    private readonly string _lookupKey;
    private readonly SourcePaths _paths;
    private readonly List<(Compilation Compilation, SourceCodeKind Kind)> _sourceInputs = [];
    private readonly Dictionary<string, ManifestBuilder> _metadataGraphs = new(StringComparer.Ordinal);

    public ManifestBuilder(string rootDirectory, IEnumerable<RequestRule>? rules = null, IEnumerable<LookupColumn>? lookups = null)
    {
        var columns = lookups?.ToList();
        _analysis = new AnalysisBuilder(rootDirectory, rules, columns);
        _rootDirectory = rootDirectory;
        _lookupKey = AnalysisBuilder.LookupKey(columns ?? []);
        _paths = new SourcePaths(rootDirectory);
    }

    private ManifestBuilder(string rootDirectory, AnalysisBuilder analysis, string lookupKey)
    {
        _analysis = analysis;
        _rootDirectory = rootDirectory;
        _lookupKey = lookupKey;
        _paths = new SourcePaths(rootDirectory);
    }

    // Frontends can evaluate/capture through the controlled engine API; no engine collections are exposed.
    internal AnalysisBuilder ToAnalysis() => _analysis;
    internal ExtractedAnalysis Extracted() => _analysis.Extracted();

    /// <inheritdoc cref="AnalysisBuilder.AddPluginSteps"/>
    public void AddPluginSteps(IEnumerable<PluginStepRegistration> steps) => _analysis.AddPluginSteps(steps);
    /// <inheritdoc cref="AnalysisBuilder.AddWorkflows"/>
    public void AddWorkflows(IEnumerable<WorkflowRegistration> workflows) => _analysis.AddWorkflows(workflows);
    /// <inheritdoc cref="AnalysisBuilder.AddPrivilegeCatalog"/>
    public void AddPrivilegeCatalog(IEnumerable<PrivilegeDefinition> privileges, IEnumerable<CustomApiDefinition> customApis) =>
        _analysis.AddPrivilegeCatalog(privileges, customApis);
    /// <inheritdoc cref="AnalysisBuilder.AddEntryMethods"/>
    public void AddEntryMethods(IEnumerable<string> methods) => _analysis.AddEntryMethods(methods);
    /// <inheritdoc cref="AnalysisBuilder.AddOperation"/>
    public void AddOperation(string message, string table, IEnumerable<string>? columns = null) => _analysis.AddOperation(message, table, columns);
    /// <inheritdoc cref="AnalysisBuilder.Build"/>
    public Manifest Build(IEnumerable<string>? roleGovernedTables = null, EntryPointSelector? scope = null) => _analysis.Build(roleGovernedTables, scope);
    /// <inheritdoc cref="AnalysisBuilder.UnmatchedEntryMethods"/>
    public IReadOnlyList<string> UnmatchedEntryMethods() => _analysis.UnmatchedEntryMethods();

    /// <summary>Copies extracted source summaries, replacing check-time plugin and lookup metadata.
    /// The graph is read-only during Build. Loaded compilations and metadata-dependent summaries are reused;
    /// entry point evaluation and role coverage are always fresh.</summary>
    public AnalysisBuilder WithMetadata(PermissionMetadata metadata)
    {
        if (metadata is null) throw new ArgumentNullException(nameof(metadata));
        var key = AnalysisBuilder.LookupKey(metadata.Lookups);
        var graphSource = this;
        if (key != _lookupKey)
        {
            lock (_metadataGraphs)
            {
                if (!_metadataGraphs.TryGetValue(key, out graphSource))
                {
                    // Compilations are loaded once. Extract a metadata-dependent graph once per lookup
                    // catalog, then reuse it; role coverage and entry point evaluation are never cached.
                    graphSource = new ManifestBuilder(_rootDirectory, _analysis.ForSourceLookups(metadata.Lookups), key);
                    foreach (var input in _sourceInputs) graphSource.Add(input.Compilation, input.Kind, default);
                    _metadataGraphs.Add(key, graphSource);
                }
            }
        }
        return _analysis.WithMetadata(metadata, graphSource._analysis);
    }

    /// <summary>
    /// Adds the code in <paramref name="compilation"/>. Returns <c>false</c> when the compilation doesn't
    /// reference the Dataverse SDK, so it can't contain any operations.
    /// </summary>
    public bool Add(Compilation compilation, CancellationToken cancellationToken = default) => Add(compilation, SourceCodeKind.Analyzed, cancellationToken);

    /// <summary>
    /// Adds the code of a library the analyzed code references, such as a data access library that several apps share.
    /// Its entry points are reported and what the analyzed code calls in it is analyzed, but its methods that no entry
    /// point reaches aren't reported as unreached: other apps may call them. Code that
    /// <see cref="Add(Compilation, CancellationToken)"/> adds as well is reported. Returns <c>false</c> when the
    /// compilation doesn't reference the Dataverse SDK.
    /// </summary>
    public bool AddReferencedCode(Compilation compilation, CancellationToken cancellationToken = default) => Add(compilation, SourceCodeKind.Referenced, cancellationToken);

    /// <summary>
    /// Adds plugin code from outside the analyzed solution, such as the plugins of the environment an Azure Function
    /// app calls. Its plugin steps and custom APIs run when operations fire them, but its entry points and unreached
    /// methods aren't reported, unless a scope selects them. Code that <see cref="Add(Compilation, CancellationToken)"/>
    /// adds as well is reported. Returns <c>false</c> when the compilation doesn't reference the Dataverse SDK.
    /// </summary>
    public bool AddPluginCode(Compilation compilation, CancellationToken cancellationToken = default) => Add(compilation, SourceCodeKind.PluginCode, cancellationToken);

    /// <summary>
    /// Whether the code the last <c>Add</c>, <c>AddReferencedCode</c> or <c>AddPluginCode</c> call added has code the
    /// compiler couldn't bind, such as a call to a method or on a type it didn't find. Operations in that code are
    /// missed. Its compile errors are worth reporting then; without it, the declarations and syntax are what's left to
    /// check.
    /// </summary>
    public bool LastAddedHasUnboundCode { get; private set; }

    private bool Add(Compilation compilation, SourceCodeKind added, CancellationToken cancellationToken)
    {
        LastAddedHasUnboundCode = false;
        if (XrmSymbols.Create(compilation) is not { } symbols) return false;

        var metadata = _analysis.ExtractionMetadata();
        var extractor = new SummaryExtractor(compilation, symbols, _paths, metadata.Rules, metadata.Lookups);
        var summaries = extractor.Extract(cancellationToken);
        LastAddedHasUnboundCode = extractor.HasUnboundCode;
        var discovery = new EntryPointDiscovery(compilation, symbols, _paths).Discover(cancellationToken);
        _analysis.Ingest(summaries, discovery.Entries, discovery.Plugins, added);
        _sourceInputs.Add((compilation, added));
        _metadataGraphs.Clear();
        return true;
    }
}
