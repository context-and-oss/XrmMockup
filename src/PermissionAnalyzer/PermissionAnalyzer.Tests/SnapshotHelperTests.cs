using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using XrmMockup.PermissionAnalyzer.Engine.Snapshots;
using XrmMockup.PermissionAnalyzer.Tool.Metadata;
using XrmMockup.PermissionAnalyzer.Tool.Options;
using XrmMockup.PermissionAnalyzer.Workspace;

namespace XrmMockup.PermissionAnalyzer.Tests;

public class SnapshotHelperTests
{
    // Run in the helper's own output directory: CLI tests may resolve different dependencies
    // from ASP.NET's shared framework, which must not contaminate this executable's graph.
    private static string HelperOutput => Path.GetFullPath(Path.Combine(TestMetadata.DirectoryPath,
        "../../PermissionSnapshot/bin", new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name, "net10.0"));

    [Fact]
    public void HelperRuntimeGraphHasNoCliOrWebDependencies()
    {
        using var deps = JsonDocument.Parse(File.ReadAllText(Path.Combine(HelperOutput, "PermissionSnapshot.deps.json")));
        var names = deps.RootElement.GetProperty("libraries").EnumerateObject().Select(p => p.Name).ToList();
        Assert.Contains(names, n => n.StartsWith("XrmMockup.PermissionAnalyzer.Workspace/", StringComparison.Ordinal));
        foreach (var forbidden in new[] { "XrmMockup.PermissionAnalyzer.Tool", "ToolsCommon", "Tools.Common", "Microsoft.AspNetCore", "System.CommandLine" })
            Assert.DoesNotContain(names, n => n.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
        using var runtime = JsonDocument.Parse(File.ReadAllText(Path.Combine(HelperOutput, "PermissionSnapshot.runtimeconfig.json")));
        Assert.DoesNotContain("AspNetCore", runtime.RootElement.GetRawText());
    }

    [Fact]
    public async Task HelperUsesCompleteSharedCaptureAndRetainsSourceDiagnostics()
    {
        var directory = Directory.CreateTempSubdirectory("snapshot-helper-").FullName;
        try
        {
            var project = Path.Combine(directory, "App.csproj");
            var sdk = System.Security.SecurityElement.Escape(typeof(Microsoft.Xrm.Sdk.IPlugin).Assembly.Location);
            await File.WriteAllTextAsync(project, $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>
                  <ItemGroup><Reference Include="Microsoft.Xrm.Sdk"><HintPath>{sdk}</HintPath></Reference></ItemGroup>
                </Project>
                """);
            await File.WriteAllTextAsync(Path.Combine(directory, "App.cs"), """
                using System; using Microsoft.Xrm.Sdk; using Microsoft.Xrm.Sdk.Query;
                public class App {
                    public void Run(IOrganizationService service) { service.Retrieve("account", Guid.Empty, new ColumnSet()); }
                    public void Other(IOrganizationService service) { service.Delete("contact", Guid.Empty); }
                    public void Broken() { MissingMethod(); }
                }
                """);
            await File.WriteAllTextAsync(Path.Combine(directory, "appsettings.json"), """
                { "XrmMockup": { "Permissions": { "EntryPoints": ["App.Run", "App.Other"] } } }
                """);
            await Run(directory, "restore", project, "--ignore-failed-sources");
            var output = Path.Combine(directory, "helper.json");
            await Run(directory, Path.Combine(HelperOutput, "PermissionSnapshot.dll"), project, TestMetadata.DirectoryPath, output);
            var snapshot = AnalysisSnapshot.Read(output);
            Assert.Equal(AnalysisSnapshot.CurrentSchemaVersion, snapshot.SchemaVersion);
            Assert.NotEmpty(snapshot.Inputs.Projects);
            Assert.Equal(new[] { "App.Other", "App.Run" }, snapshot.Graph.EntryMethods);
            Assert.NotEmpty(snapshot.Diagnostics);
            Assert.NotEmpty(snapshot.ColumnCatalog);
            Assert.DoesNotContain(snapshot.Graph.Entries, e => e.Kind == XrmMockup.PermissionAnalyzer.Core.Model.EntryPointKind.Operation);

            var configuration = ConfigReader.Read(Path.Combine(directory, "appsettings.json"));
            var settings = AnalysisSettings.Resolve(project, TestMetadata.DirectoryPath, configuration);
            var shared = await SourceCapture.LoadAsync(settings, configuration.Permissions, NullLoggerFactory.Instance, CancellationToken.None);
            var expected = shared.Snapshot(settings, configuration.Permissions, RoleLoader.Load(TestMetadata.DirectoryPath),
                snapshot.AnalyzerVersion, AnalysisProvenanceCapture.RepositoryPath(directory));
            var expectedPath = Path.Combine(directory, "shared.json");
            await expected.SaveAsync(expectedPath, CancellationToken.None);
            Assert.Equal(await File.ReadAllTextAsync(expectedPath), await File.ReadAllTextAsync(output));

            var sourceManifest = shared.Builder.Build(["account", "contact"]).WithDiagnostics(shared.Diagnostics);
            var replayManifest = XrmMockup.PermissionAnalyzer.Core.Analysis.AnalysisBuilder.Restore(directory, snapshot.Graph)
                .Build(["account", "contact"]).WithDiagnostics(snapshot.Diagnostics);
            Assert.Equal(2, replayManifest.EntryPoints.Count);
            Assert.True(replayManifest.Incomplete);
            Assert.Equal(JsonSerializer.Serialize(sourceManifest), JsonSerializer.Serialize(replayManifest));

            var cliPath = Path.Combine(directory, "cli.json");
            await Run(directory, typeof(XrmMockup.PermissionAnalyzer.Tool.Commands.AnalysisRunner).Assembly.Location,
                "--solution", project, "--metadata", TestMetadata.DirectoryPath, "--save-snapshot", cliPath);
            var cli = AnalysisSnapshot.Read(cliPath);
            // Owning assemblies may have different product versions, not different extraction semantics.
            await (snapshot with { AnalyzerVersion = cli.AnalyzerVersion }).SaveAsync(output, CancellationToken.None);
            Assert.Equal(await File.ReadAllTextAsync(cliPath), await File.ReadAllTextAsync(output));

            // Strict reading must not depend on the helper or source still being available.
            File.Delete(project);
            Assert.Equal(snapshot.Diagnostics.Count, AnalysisSnapshot.Read(output).Diagnostics.Count);
        }
        finally { Directory.Delete(directory, recursive: true); }
    }

    private static async Task Run(string directory, params string[] arguments)
    {
        var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
        {
            WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false
        };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        try
        {
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(2));
            var streams = await Task.WhenAll(stdout, stderr).WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(process.ExitCode == 0, string.Join("\n", streams));
        }
        catch (TimeoutException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
            var streams = await Task.WhenAll(stdout, stderr).WaitAsync(TimeSpan.FromSeconds(10));
            throw new Xunit.Sdk.XunitException($"dotnet {string.Join(' ', arguments)} timed out.\n{string.Join("\n", streams)}");
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
        }
    }
}
