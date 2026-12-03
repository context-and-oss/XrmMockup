#if DATAVERSE_SERVICE_CLIENT
using System;
using System.IO;
using System.Threading.Tasks;
using DG.Tools.XrmMockup;
using DG.Some.Namespace;
using Xunit;
using XrmMockup.PermissionAnalyzer;
using XrmPluginCore.Enums;

namespace DG.XrmMockupTest
{
    public class TestPermissionSourceLoading : UnitTestBase
    {
        public TestPermissionSourceLoading(XrmMockupFixture fixture) : base(fixture) { }

        [Fact]
        public async Task SourceLoadingIsAvailableAutomaticallyAndMatchesTheSnapshot()
        {
            var directory = new DirectoryInfo(System.AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "XrmMockup.slnx"))) directory = directory.Parent;
            Assert.NotNull(directory);
            var source = await PermissionAnalysis.LoadAsync(Path.Combine(directory.FullName, "tests/TestPluginAssembly365/TestPluginAssembly365.csproj"));
            var snapshot = PermissionAnalysis.LoadSnapshot(Path.Combine(System.AppContext.BaseDirectory, "permissions.snapshot.json"));
            var scope = PermissionSelector.Plugin<AccountTagPlugin>(EventOperation.Create, ExecutionStage.PostOperation);
            var liveResult = crm.CheckPermissions(source, scope, SecurityRoles.XrmMockupTestAccessTeam);
            var replayResult = crm.CheckPermissions(snapshot, scope, SecurityRoles.XrmMockupTestAccessTeam);
            liveResult.ThrowIfFailed();
            replayResult.ThrowIfFailed();
            Assert.Equal(System.Text.Json.JsonSerializer.Serialize(liveResult.Manifest), System.Text.Json.JsonSerializer.Serialize(replayResult.Manifest));
        }

    }
}
#endif
