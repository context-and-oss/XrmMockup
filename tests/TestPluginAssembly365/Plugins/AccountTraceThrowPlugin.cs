using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    /// <summary>
    /// Test plugin that traces and then throws, used to verify that XrmMockup captures
    /// exception details in the grouped plugin trace log.
    /// </summary>
    public class AccountTraceThrowPlugin : TestPlugin
    {
        public const string ThrowMessage = "AccountTraceThrowPlugin failed on purpose";

        public AccountTraceThrowPlugin()
        {
            RegisterStep<Account, AccountStepService>(EventOperation.Create, ExecutionStage.PreOperation,
                service => service.TraceAndThrow);
        }
    }
}
