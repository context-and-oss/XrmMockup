using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    /// <summary>
    /// Test plugin that deletes the target account in a post-Update operation.
    /// Used to verify that XrmMockup handles record deletion inside a post-operation plugin gracefully.
    /// </summary>
    public class AccountDeleteInPostPlugin : TestPlugin
    {
        public AccountDeleteInPostPlugin()
        {
            RegisterStep<Account, AccountStepService>(EventOperation.Update, ExecutionStage.PostOperation,
                service => service.DeleteAccount);
        }
    }
}
