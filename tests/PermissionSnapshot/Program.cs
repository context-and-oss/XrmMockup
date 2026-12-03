using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using XrmMockup.PermissionAnalyzer.Workspace;
using XrmMockup.PermissionAnalyzer.Tool.Options;
using XrmMockup.PermissionAnalyzer.Tool.Metadata;

// Configuration/environment overrides affect extraction even when no file changes.
if (args is ["--fingerprint-config"])
{
    Console.WriteLine(AnalysisProvenanceCapture.ConfigurationHash(ConfigReader.Read(null).Permissions, noRoles: true));
    return;
}

// Test-only executable, not the CLI. Use the shared complete capture and strict snapshot writer.
if (args.Length != 3)
    throw new ArgumentException("Expected project path, metadata directory, and snapshot output path.");

var configuration = ConfigReader.Read(null);
var settings = AnalysisSettings.Resolve(args[0], args[1], configuration);
var capture = await SourceCapture.LoadAsync(settings, configuration.Permissions, NullLoggerFactory.Instance, CancellationToken.None);
var version = typeof(PermissionAnalysisLoader).Assembly
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown";
var roles = RoleLoader.Load(settings.MetadataDirectory!);
var snapshot = capture.Snapshot(settings, configuration.Permissions, roles.Count == 0 ? null : roles, version,
    AnalysisProvenanceCapture.RepositoryPath(Path.GetDirectoryName(settings.Target)!));
await snapshot.SaveAsync(args[2], CancellationToken.None);
