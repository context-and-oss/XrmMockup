using Microsoft.CodeAnalysis;
using XrmMockup.PermissionAnalyzer.Core.Discovery;
using XrmMockup.PermissionAnalyzer.Core.Extraction;
using XrmMockup.PermissionAnalyzer.Core.Graph;
using XrmMockup.PermissionAnalyzer.Core.Model;

namespace XrmMockup.PermissionAnalyzer.Core.Analysis;

/// <summary>Extracts Roslyn compilations into the framework-independent analysis engine.</summary>
public sealed class ManifestBuilder(string rootDirectory, IEnumerable<RequestRule>? rules = null, IEnumerable<LookupColumn>? lookups = null)
    : AnalysisBuilder(rootDirectory, rules, lookups)
{
    private readonly SourcePaths _paths = new(rootDirectory);
    private readonly List<(Compilation Compilation, AddedCode Kind)> _sourceInputs = [];
    private readonly Dictionary<string, ManifestBuilder> _metadataGraphs = new(StringComparer.Ordinal);

    /// <summary>Copies extracted source summaries, replacing check-time plugin and lookup metadata.
    /// The graph is read-only during Build. Loaded compilations and metadata-dependent summaries are reused;
    /// entry point evaluation and role coverage are always fresh.</summary>
    public override AnalysisBuilder WithMetadata(PermissionMetadata metadata)
    {
        if (metadata is null) throw new ArgumentNullException(nameof(metadata));
        var key = LookupKey(metadata.Lookups);
        var graphSource = this;
        if (key != _lookupKey)
        {
            lock (_metadataGraphs)
            {
                if (!_metadataGraphs.TryGetValue(key, out graphSource))
                {
                    // Compilations are loaded once. Extract a metadata-dependent graph once per lookup
                    // catalog, then reuse it; role coverage and entry point evaluation are never cached.
                    graphSource = new ManifestBuilder(_rootDirectory, _customRules, metadata.Lookups);
                    foreach (var input in _sourceInputs) graphSource.Add(input.Compilation, input.Kind, default);
                    _metadataGraphs.Add(key, graphSource);
                }
            }
        }
        return new AnalysisBuilder(this, graphSource, metadata);
    }

    /// <summary>
    /// Adds the code in <paramref name="compilation"/>. Returns <c>false</c> when the compilation doesn't
    /// reference the Dataverse SDK, so it can't contain any operations.
    /// </summary>
    public bool Add(Compilation compilation, CancellationToken cancellationToken = default) => Add(compilation, AddedCode.Analyzed, cancellationToken);

    /// <summary>
    /// Adds the code of a library the analyzed code references, such as a data access library that several apps share.
    /// Its entry points are reported and what the analyzed code calls in it is analyzed, but its methods that no entry
    /// point reaches aren't reported as unreached: other apps may call them. Code that
    /// <see cref="Add(Compilation, CancellationToken)"/> adds as well is reported. Returns <c>false</c> when the
    /// compilation doesn't reference the Dataverse SDK.
    /// </summary>
    public bool AddReferencedCode(Compilation compilation, CancellationToken cancellationToken = default) => Add(compilation, AddedCode.Referenced, cancellationToken);

    /// <summary>
    /// Adds plugin code from outside the analyzed solution, such as the plugins of the environment an Azure Function
    /// app calls. Its plugin steps and custom APIs run when operations fire them, but its entry points and unreached
    /// methods aren't reported, unless a scope selects them. Code that <see cref="Add(Compilation, CancellationToken)"/>
    /// adds as well is reported. Returns <c>false</c> when the compilation doesn't reference the Dataverse SDK.
    /// </summary>
    public bool AddPluginCode(Compilation compilation, CancellationToken cancellationToken = default) => Add(compilation, AddedCode.PluginCode, cancellationToken);

    /// <summary>
    /// Whether the code the last <c>Add</c>, <c>AddReferencedCode</c> or <c>AddPluginCode</c> call added has code the
    /// compiler couldn't bind, such as a call to a method or on a type it didn't find. Operations in that code are
    /// missed. Its compile errors are worth reporting then; without it, the declarations and syntax are what's left to
    /// check.
    /// </summary>
    public bool LastAddedHasUnboundCode { get; private set; }

    private enum AddedCode { Analyzed, Referenced, PluginCode }

    private bool Add(Compilation compilation, AddedCode added, CancellationToken cancellationToken)
    {
        var cascadesOnly = added == AddedCode.PluginCode;
        LastAddedHasUnboundCode = false;
        if (XrmSymbols.Create(compilation) is not { } symbols) return false;

        _sourceInputs.Add((compilation, added));
        _metadataGraphs.Clear();
        var extractor = new SummaryExtractor(compilation, symbols, _paths, _rules, _lookups);
        var summaries = extractor.Extract(cancellationToken);
        LastAddedHasUnboundCode = extractor.HasUnboundCode;
        if (added == AddedCode.Analyzed) _reportedNodes.UnionWith(summaries.Nodes.Keys);
        _graph.Merge(summaries);

        var discovery = new EntryPointDiscovery(compilation, symbols, _paths).Discover(cancellationToken);
        foreach (var entry in discovery.Entries)
        {
            if (!cascadesOnly) _cascadeOnlyEntries.Remove(entry.Id);
            else if (!_entries.ContainsKey(entry.Id)) _cascadeOnlyEntries.Add(entry.Id);
            AddEntry(entry);
        }
        foreach (var plugin in discovery.Plugins)
        {
            var key = Key(plugin);
            if (!cascadesOnly) _cascadeOnlyPlugins.Remove(key);
            else if (!_plugins.ContainsKey(key)) _cascadeOnlyPlugins.Add(key);

            if (_plugins.TryGetValue(key, out var existing)) _plugins[key] = existing with { HasCodeSteps = existing.HasCodeSteps || plugin.HasCodeSteps };
            else _plugins.Add(key, plugin);
        }
        return true;
    }

}
