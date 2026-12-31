using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace.Test
{
    public class Sync1WithExecutionOrder : TestPlugin
    {
        public Sync1WithExecutionOrder()
        {
            RegisterStep<Contact, ExecutionOrderService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                service => service.OnSync1WithExecutionOrder)
                .SetExecutionOrder(1)
                .AddFilteredAttributes(x => x.EMailAddress1);
        }
    }
}
