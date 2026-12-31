using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace.Test
{
    public class Test7Plugin2 : TestPlugin
    {
        public Test7Plugin2()
        {
            RegisterStep<Account, ExecutionOrderService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                service => service.OnTest7Plugin2)
                .WithPostImage(x => x.Name)
                .AddFilteredAttributes(x => x.EMailAddress2)
                .SetExecutionMode(ExecutionMode.Asynchronous)
                .SetExecutionOrder(1);
        }
    }
}
