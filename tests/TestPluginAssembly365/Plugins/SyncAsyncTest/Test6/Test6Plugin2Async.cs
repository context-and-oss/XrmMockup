using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace.Test
{
    public class Test6Plugin2Async : TestPlugin
    {
        public Test6Plugin2Async()
        {
            RegisterStep<Contact, ExecutionOrderService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                service => service.OnTest6Plugin2Async)
                .SetExecutionMode(ExecutionMode.Asynchronous)
                .AddFilteredAttributes(x => x.EMailAddress1);
        }
    }
}
