namespace XrmMockup.PermissionAnalyzer.Tool.Workspace;

internal sealed record LoadedProject(string Path, string Name, IReadOnlyList<string> Symbols, string SourceHash, bool PluginCode);
