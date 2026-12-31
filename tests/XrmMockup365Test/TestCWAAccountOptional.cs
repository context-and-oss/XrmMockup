using System;
using System.IO;
using DG.XrmFramework.BusinessDomain.ServiceContext;
using Xunit;

namespace DG.XrmMockupTest
{
    public class TestCWAAccountOptional : UnitTestBase
    {
        public TestCWAAccountOptional(XrmMockupFixture fixture) : base(fixture) { }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AccountActivityReceivesOptionalDate(bool supplyDate)
        {
            crm.AddWorkflow(Path.Combine("../../..", "Metadata", "OtherWorkflows", "OptionalAccountDate.xml"));
            var account = new Account();
            if (supplyDate)
                account.LastOnHoldTime = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc);

            var id = orgAdminService.Create(account);

            var expectedDate = supplyDate ? "2024-06-15" : "0001-01-01";
            Assert.Contains($"AccountCustomActivity: {id}, {expectedDate}", crm.TraceLog);
        }
    }
}
