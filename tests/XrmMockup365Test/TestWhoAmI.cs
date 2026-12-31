using System;
using Microsoft.Crm.Sdk.Messages;
using DG.XrmFramework.BusinessDomain.ServiceContext;
using DG.Tools.XrmMockup;
using Xunit;

namespace DG.XrmMockupTest
{
    public class TestWhoAmI : UnitTestBase
    {
        public TestWhoAmI(XrmMockupFixture fixture) : base(fixture) { }

        [Fact]
        public void WhoAmIRequestForAdmin()
        {
            var whoAmI = (WhoAmIResponse)orgAdminService.Execute(new WhoAmIRequest());
            var admin = orgAdminService.Retrieve<SystemUser>(crm.AdminUser.Id);
            AssertIdentity(whoAmI, admin.Id, admin.BusinessUnitId.Id);
        }

        [Fact]
        public void WhoAmIRequestForOtherUser()
        {
            var bu = new BusinessUnit { Name = "child bu", ParentBusinessUnitId = crm.RootBusinessUnit };
            bu.Id = orgAdminUIService.Create(bu);
            var user = crm.CreateUser(orgAdminService, new SystemUser { BusinessUnitId = bu.ToEntityReference() }, SecurityRoles.XrmMockupTestReadOnly) as SystemUser;
            var service = crm.CreateOrganizationService(user.Id);
            var whoAmI = (WhoAmIResponse)service.Execute(new WhoAmIRequest());
            var admin = (WhoAmIResponse)orgAdminService.Execute(new WhoAmIRequest());
            Assert.Equal(admin.OrganizationId, whoAmI.OrganizationId);
            AssertIdentity(whoAmI, user.Id, bu.Id);
        }

        private static void AssertIdentity(WhoAmIResponse response, Guid expectedUserId, Guid expectedBusinessUnitId)
        {
            Assert.NotEqual(Guid.Empty, response.OrganizationId);
            Assert.NotEqual(Guid.Empty, response.UserId);
            Assert.NotEqual(Guid.Empty, response.BusinessUnitId);
            Assert.Equal(expectedUserId, response.UserId);
            Assert.Equal(expectedBusinessUnitId, response.BusinessUnitId);
        }
    }
}