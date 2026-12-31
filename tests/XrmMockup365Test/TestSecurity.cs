using System.ServiceModel;
using DG.Tools.XrmMockup;
using DG.XrmFramework.BusinessDomain.ServiceContext;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Xrm.Sdk;
using Xunit;
using XrmPluginCore.Enums;

namespace DG.XrmMockupTest
{
    public class TestSecurity : UnitTestBase
    {
        public TestSecurity(XrmMockupFixture fixture) : base(fixture) { }

        [Fact]
        public void ChildPreCreateUsesCallersTeamPrivilegesToCreateParent()
        {
            crm.RegisterAdditionalPlugins(PluginRegistrationScope.Temporary, typeof(ChildPreCreatePlugin));
            var team = crm.CreateTeam(orgAdminService, crm.RootBusinessUnit, SecurityRoles.XrmMockupTestAccessTeam);
            var user = crm.CreateUser(orgAdminService, crm.RootBusinessUnit, SecurityRoles.XrmMockupTestReadOnly);
            var service = crm.CreateOrganizationService(user.Id);

            var denied = Assert.Throws<FaultException>(() => service.Create(new ctx_parent()));
            Assert.Contains("does not have Create access", denied.Message);
            crm.AddUsersToTeam(team.ToEntityReference(), user.ToEntityReference());

            var childId = service.Create(new ctx_child());
            var child = orgAdminService.Retrieve<ctx_child>(childId);
            Assert.NotNull(child.ctx_ParentId);
            Assert.Equal(ctx_parent.EntityLogicalName, child.ctx_ParentId.LogicalName);
            var parent = orgAdminService.Retrieve<ctx_parent>(child.ctx_ParentId.Id);
            Assert.Equal(user.Id, parent.CreatedBy.Id);
        }

        public class ChildPreCreatePlugin : XrmPluginCore.Plugin
        {
            public ChildPreCreatePlugin()
            {
                RegisterStep<ctx_child, ChildService>(EventOperation.Create, ExecutionStage.PreOperation, s => s.CreateParent());
            }

            protected override IServiceCollection OnBeforeBuildServiceProvider(IServiceCollection services)
                => services.AddScoped<ChildService>();
        }

        public class ChildService
        {
            private readonly IPluginExecutionContext context;
            private readonly IOrganizationService service;

            public ChildService(IPluginExecutionContext context, IOrganizationServiceFactory factory)
            {
                this.context = context;
                service = factory.CreateOrganizationService(context.UserId);
            }

            public void CreateParent()
            {
                var parentId = service.Create(new ctx_parent());
                var child = (Entity)context.InputParameters["Target"];
                child["ctx_parentid"] = new EntityReference(ctx_parent.EntityLogicalName, parentId);
            }
        }
    }
}
