using Xunit;
using CR = XrmMockup.MetadataGenerator.Core.Readers;
using XrmMockup.MetadataGenerator.Tool.Tests.Fixtures;

namespace XrmMockup.MetadataGenerator.Tool.Tests.Readers.OrganizationReader;

/// <summary>
/// Tests for OrganizationReader.GetBaseOrganizationAsync.
/// </summary>
public class GetBaseOrganizationTests : ReaderTestBase
{
    private readonly CR.OrganizationReader _reader;

    public GetBaseOrganizationTests()
    {
        var logger = CreateLogger<CR.OrganizationReader>();
        _reader = new CR.OrganizationReader(ServiceProvider, logger);
    }

    [Fact]
    public async Task GetBaseOrganizationAsync_ReturnsOrganization()
    {
        var result = await _reader.GetBaseOrganizationAsync();

        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal(ServiceProvider.ConnectedOrgId, result.Id);
        Assert.Equal("organization", result.LogicalName);
    }

    [Fact]
    public async Task GetBaseOrganizationAsync_ReturnsOrganizationWithAttributes()
    {
        var result = await _reader.GetBaseOrganizationAsync();

        Assert.NotNull(result);
        Assert.NotEmpty(result.Attributes);
    }
}
