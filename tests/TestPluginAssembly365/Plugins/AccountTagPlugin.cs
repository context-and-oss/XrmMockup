using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    /// <summary>
    /// Test plugin that traces where the optional 'tag' request parameter is visible in each stage of a Create.
    /// </summary>
    public class AccountTagPlugin : TestPlugin
    {
        public AccountTagPlugin()
        {
            RegisterStep<Account, AccountStepService>(EventOperation.Create, ExecutionStage.PreValidation,
                service => service.TraceTag);
            RegisterStep<Account, AccountStepService>(EventOperation.Create, ExecutionStage.PreOperation,
                service => service.TraceTag);
            RegisterStep<Account, AccountStepService>(EventOperation.Create, ExecutionStage.PostOperation,
                service => service.TraceTag);
        }
    }
}
