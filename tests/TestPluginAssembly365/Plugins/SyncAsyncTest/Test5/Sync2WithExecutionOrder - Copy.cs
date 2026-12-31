using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace.Test
{
    public class Sync2WithExecutionOrder : TestPlugin
    {
        public Sync2WithExecutionOrder()
        {
            RegisterStep<Contact, ExecutionOrderService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                service => service.OnSync2WithExecutionOrder)
                .SetExecutionOrder(2)
                .AddFilteredAttributes(x => x.EMailAddress1);
        }
    }
}
