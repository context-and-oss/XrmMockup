using XrmMockup.PermissionAnalyzer.Tool.Workspace;

namespace XrmMockup.PermissionAnalyzer.Tool.Output;

internal sealed record AnalysisProvenance(string Target, IReadOnlyList<LoadedProject> Projects, IReadOnlyList<string> Exclusions,
    string ConfigurationHash, IReadOnlyList<InputFingerprint> Metadata);

internal sealed record InputFingerprint(string Path, string Sha256);
