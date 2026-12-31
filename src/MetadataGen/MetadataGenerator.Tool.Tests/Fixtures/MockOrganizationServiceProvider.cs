using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using XrmMockup.MetadataGenerator.Core.Connection;

namespace XrmMockup.MetadataGenerator.Tool.Tests.Fixtures;

public sealed class MockOrganizationServiceProvider(IOrganizationService service) : IOrganizationServiceProvider
{
    public IOrganizationService Service { get; } = service;
    public string ConnectedHost => "test.crm.dynamics.com";
    public Guid ConnectedOrgId => ((WhoAmIResponse)Service.Execute(new WhoAmIRequest())).OrganizationId;
}
