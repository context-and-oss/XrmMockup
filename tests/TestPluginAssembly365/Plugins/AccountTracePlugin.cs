using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    /// <summary>
    /// Test plugin that emits trace messages during a post-Create operation.
    /// Used to verify that XrmMockup collects trace messages and exposes them via TraceLog.
    /// </summary>
    public class AccountTracePlugin : TestPlugin
    {
        public AccountTracePlugin()
        {
            RegisterStep<Account, AccountStepService>(EventOperation.Create, ExecutionStage.PostOperation,
                service => service.TraceAccount);
        }
    }
}
