using XrmMockup.PermissionAnalyzer.Core.Extraction;
using XrmMockup.PermissionAnalyzer.Core.Graph;
using XrmMockup.PermissionAnalyzer.Core.Model;

namespace XrmMockup.PermissionAnalyzer.Core.Analysis;

internal enum SourceCodeKind { Analyzed, Referenced, PluginCode }

public sealed partial class AnalysisBuilder
{
    private bool _graphShared;

    // Extraction gets its own controlled helpers, never the evaluator's mutable rule cache or state.
    internal (RequestRules Rules, LookupColumns Lookups) ExtractionMetadata() =>
        (new RequestRules(_rules.CustomDefinitions, _rules.BuiltInDefinitions), new LookupColumns(_lookups.Columns));

    internal AnalysisBuilder ForSourceLookups(IEnumerable<LookupColumn> lookups) =>
        new(_rootDirectory, _rules.CustomDefinitions, lookups);

    // Keep setup/catalog metadata from this builder, but source facts from a lookup-dependent extraction.
    internal AnalysisBuilder WithMetadata(PermissionMetadata metadata, AnalysisBuilder graphSource)
    {
        if (metadata is null) throw new ArgumentNullException(nameof(metadata));
        return new AnalysisBuilder(this, graphSource, metadata);
    }

    /// <summary>Consumes a completed extraction. Engine alone owns merging and discovery/reporting bookkeeping.
    /// The caller must not mutate the summaries or discovery facts after ingestion.</summary>
    internal void Ingest(CallGraph summaries, IEnumerable<EntryCandidate> entries,
        IEnumerable<PluginClass> plugins, SourceCodeKind kind)
    {
        // Metadata evaluations share read-only graphs. Later additions must not change existing copies.
        if (_graphShared)
        {
            _graph = CopyGraph(_graph);
            _graphShared = false;
        }
        if (kind == SourceCodeKind.Analyzed) _reportedNodes.UnionWith(summaries.Nodes.Keys);
        _graph.Merge(summaries);

        var cascadesOnly = kind == SourceCodeKind.PluginCode;
        foreach (var entry in entries)
        {
            if (!cascadesOnly) _cascadeOnlyEntries.Remove(entry.Id);
            else if (!_entries.ContainsKey(entry.Id)) _cascadeOnlyEntries.Add(entry.Id);
            AddEntry(entry);
        }
        foreach (var plugin in plugins)
        {
            var key = Key(plugin);
            if (!cascadesOnly) _cascadeOnlyPlugins.Remove(key);
            else if (!_plugins.ContainsKey(key)) _cascadeOnlyPlugins.Add(key);
            if (_plugins.TryGetValue(key, out var existing))
                _plugins[key] = existing with { HasCodeSteps = existing.HasCodeSteps || plugin.HasCodeSteps };
            else _plugins.Add(key, plugin);
        }
    }

    private static CallGraph CopyGraph(CallGraph source)
    {
        var copy = new CallGraph();
        foreach (var node in source.Nodes.Values)
        {
            var clone = new NodeSummary(node.Id, node.Member, node.Display, node.Type, node.IsConstructor,
                node.Declaration, node.MemberDeclaration);
            clone.Accesses.AddRange(node.Accesses);
            clone.Calls.AddRange(node.Calls);
            clone.Lambdas.UnionWith(node.Lambdas);
            clone.Returns.AddRange(node.Returns);
            foreach (var pair in node.ReturnTables) clone.ReturnTables.Add(pair.Key, pair.Value);
            clone.FieldWrites.AddRange(node.FieldWrites);
            copy.Nodes.Add(clone.Id, clone);
        }
        // Ingestion never changes an existing type or the facts themselves, only node containers.
        foreach (var pair in source.Types) copy.Types.Add(pair.Key, pair.Value);
        foreach (var pair in source.Registrations)
            foreach (var implementation in pair.Value) copy.Register(pair.Key, implementation);
        return copy;
    }
}
