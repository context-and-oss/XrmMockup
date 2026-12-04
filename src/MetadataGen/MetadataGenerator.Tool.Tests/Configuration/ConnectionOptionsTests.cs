extern alias MetadataGenTool;

using System.CommandLine;
using DataverseConnection;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using MetadataGenTool::XrmMockup.MetadataGenerator.Tool.Extensions;
using MetadataGenTool::XrmMockup.MetadataGenerator.Tool.Options;

namespace XrmMockup.MetadataGenerator.Tool.Tests.Configuration;

// Configuration loading depends on the process working directory and environment.
[CollectionDefinition("Connection configuration", DisableParallelization = true)]
public class ConnectionConfigurationCollection;

[Collection("Connection configuration")]
public class ConnectionOptionsTests
{
    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000001")]
    [InlineData("contoso.onmicrosoft.com")]
    public void TenantId_IsForwardedWithOtherConnectionOptions(string tenantId)
    {
        var options = new ConnectionOptions();
        var command = CreateCommand(options);

        var result = command.Parse([
            "--tenant-id", tenantId,
            "--dataverse-url", "https://example.crm4.dynamics.com",
            "--credential-type", "DEVICECODE"
        ]);

        Assert.Empty(result.Errors);
        var overrides = options.GetOverrides(result).Values;
        Assert.Equal(tenantId, overrides["DataverseTenantId"]);
        Assert.Equal("https://example.crm4.dynamics.com", overrides["DataverseUrl"]);
        Assert.Equal("devicecode", overrides["DataverseCredentialType"]);
    }

    [Fact]
    public void TenantId_RequiresAValue()
    {
        var options = new ConnectionOptions();
        var result = CreateCommand(options).Parse(["--tenant-id"]);

        Assert.NotEmpty(result.Errors);
    }

    [Theory]
    [InlineData(null, null, null, null)]
    [InlineData("file-tenant", null, null, "file-tenant")]
    [InlineData("file-tenant", null, "environment-tenant", "environment-tenant")]
    [InlineData("file-tenant", "cli-tenant", "environment-tenant", "cli-tenant")]
    [InlineData("file-tenant", " ", "environment-tenant", "environment-tenant")]
    public void TenantId_ReachesDataverseConnectionWithConfigurationPrecedence(
        string? fileTenantId, string? cliTenantId, string? environmentTenantId, string? expectedTenantId)
    {
        var originalDirectory = Directory.GetCurrentDirectory();
        var originalTenant = Environment.GetEnvironmentVariable("DataverseTenantId");
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(directory);

        try
        {
            File.WriteAllText(Path.Combine(directory, "appsettings.json"),
                System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, string?>
                {
                    ["DataverseTenantId"] = fileTenantId
                }));
            Directory.SetCurrentDirectory(directory);
            Environment.SetEnvironmentVariable("DataverseTenantId", environmentTenantId);

            var options = new ConnectionOptions();
            var result = CreateCommand(options).Parse(
                cliTenantId is null ? [] : ["--tenant-id", cliTenantId]);
            Assert.Empty(result.Errors);
            var overrides = options.GetOverrides(result);
            Assert.Equal(!string.IsNullOrWhiteSpace(cliTenantId), overrides.Values.ContainsKey("DataverseTenantId"));

            var services = new ServiceCollection();
            services.AddToolConfiguration(overrides);
            DataverseOptions? boundOptions = null;
            // Resolving the factory binds configuration without connecting to Dataverse.
            services.AddDataverseFactory(value => boundOptions = value);
            using var provider = services.BuildServiceProvider();
            provider.GetRequiredService<IServiceClientFactory>();

            Assert.NotNull(boundOptions);
            Assert.Equal(expectedTenantId, boundOptions.TenantId);
        }
        finally
        {
            Directory.SetCurrentDirectory(originalDirectory);
            Environment.SetEnvironmentVariable("DataverseTenantId", originalTenant);
            Directory.Delete(directory, recursive: true);
        }
    }

    private static RootCommand CreateCommand(ConnectionOptions options) => new()
    {
        options.DataverseUrl,
        options.CredentialType,
        options.TenantId
    };
}
