using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace.Test
{
    public class ASyncWithExecutionOrder : TestPlugin
    {
        public ASyncWithExecutionOrder()
        {
            RegisterStep<Contact, ExecutionOrderService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                service => service.OnASyncWithExecutionOrder)
                .SetExecutionMode(ExecutionMode.Asynchronous)
                .SetExecutionOrder(1)
                .AddFilteredAttributes(x => x.EMailAddress1);
        }
    }
}
