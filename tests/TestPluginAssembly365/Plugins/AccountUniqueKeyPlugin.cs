using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class AccountUniqueKeyPlugin : TestPlugin
    {
        public AccountUniqueKeyPlugin()
        {
            RegisterStep<Account, AccountStepService>(EventOperation.Create, ExecutionStage.PreOperation,
                service => service.ApplyTag);
            RegisterStep<Account, AccountStepService>(EventOperation.Update, ExecutionStage.PreOperation,
                service => service.ApplyTag);
        }
    }
}
