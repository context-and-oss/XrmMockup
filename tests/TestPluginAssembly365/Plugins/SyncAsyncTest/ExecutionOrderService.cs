using DG.XrmFramework.BusinessDomain.ServiceContext;
using Microsoft.Xrm.Sdk;
using TestPluginAssembly365.Plugins.ServiceBased;

namespace DG.Some.Namespace.Test
{
    public sealed class ExecutionOrderService
    {
        private readonly IPluginExecutionContext context;
        private readonly IOrganizationService service;

        public ExecutionOrderService(IPluginExecutionContext context, IOrganizationServiceFactory factory)
        {
            this.context = context;
            service = factory.CreateOrganizationService(context.UserId);
        }

        public void OnTest1Plugin1(Test1Plugin1_Account_Update_PostOperationPostImage? image) =>
            UpdateAccount(image.Required().Name + "pSync1");

        public void OnTest1Plugin2(Test1Plugin2_Account_Update_PostOperationPostImage? image) =>
            UpdateAccount(image.Required().Name + "Sync2");

        public void OnTest2Plugin1(Test2Plugin1_Account_Update_PostOperationPostImage? image) =>
            UpdateAccount(image.Required().Name + "ASync1");

        public void OnTest2Plugin2(Test2Plugin2_Account_Update_PostOperationPostImage? image) =>
            UpdateAccount(image.Required().Name + "ASync2");

        public void OnTest3Plugin1(Test3Plugin1_Account_Update_PostOperationPostImage? image) =>
            UpdateAccount(image.Required().Name + "Sync1");

        public void OnTest3Plugin2(Test3Plugin2_Account_Update_PostOperationPostImage? image) =>
            UpdateAccount(image.Required().Name + "ASync2");

        public void OnTest4PluginASync() => UpdateContact("ASync2");

        public void OnTest4PluginSync() => UpdateContact("Sync1");

        public void OnASyncWithExecutionOrder() => UpdateContact(", Async");

        public void OnSync1WithExecutionOrder() => UpdateContact(", Sync1");

        public void OnSync2WithExecutionOrder() => UpdateContact(", Sync2");

        public void OnTest6Plugin1Sync() => UpdateContact("Sync1", triggerEmail: true);

        public void OnTest6Plugin2Async() => UpdateContact("ASync2");

        public void OnTest6Plugin3Sync() => UpdateContact("Sync3");

        public void OnTest7Plugin1(Test7Plugin1_Account_Update_PostOperationPostImage? image) =>
            UpdateAccountAndEmail(image.Required().Name + "Sync1", image.Required().EMailAddress2);

        public void OnTest7Plugin2(Test7Plugin2_Account_Update_PostOperationPostImage? image) =>
            UpdateAccount(image.Required().Name + "ASync2");

        public void OnTest7Plugin3(Test7Plugin3_Account_Update_PostOperationPostImage? image) =>
            UpdateAccount(image.Required().Name + "Sync3");

        public void OnTest8Plugin1(Test8Plugin1_Account_Update_PostOperationPostImage? image) =>
            UpdateAccountAndEmail(image.Required().Name + "Sync1", image.Required().EMailAddress2);

        public void OnTest8Plugin3(Test8Plugin3_Account_Update_PostOperationPostImage? image) =>
            UpdateAccount(image.Required().Name + "ASync2");

        public void OnTest8Plugin2(Test8Plugin2_Account_Update_PostOperationPostImage? image) =>
            UpdateAccount(image.Required().Name + "Sync3");

        // Account steps read the snapshot, whereas contact steps read earlier steps' writes.
        private void UpdateAccount(string name) =>
            service.Update(new Account(context.PrimaryEntityId) { Name = name });

        // Include the attribute even when null to trigger the filtered nested update.
        private void UpdateAccountAndEmail(string name, string? email) =>
            service.Update(new Account(context.PrimaryEntityId) { Name = name, EMailAddress2 = email });

        private void UpdateContact(string suffix, bool triggerEmail = false)
        {
            var contact = Contact.Retrieve(service, context.PrimaryEntityId, x => x.FirstName!);
            var update = new Contact(contact.Id) { FirstName = contact.FirstName + suffix };
            if (triggerEmail) update.EMailAddress2 = "trigger@valid.com";
            service.Update(update);
        }
    }
}
