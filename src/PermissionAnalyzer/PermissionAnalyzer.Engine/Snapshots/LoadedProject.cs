namespace XrmMockup.PermissionAnalyzer.Engine.Snapshots;

internal sealed record LoadedProject(string Path, string Name, IReadOnlyList<string> Symbols, string SourceHash, bool PluginCode);
