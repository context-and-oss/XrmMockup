using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace.Test
{
    public class Test3Plugin2 : TestPlugin
    {
        public Test3Plugin2()
        {
            RegisterStep<Account, ExecutionOrderService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                service => service.OnTest3Plugin2)
                .WithPostImage(x => x.Name)
                .AddFilteredAttributes(x => x.EMailAddress1)
                .SetExecutionMode(ExecutionMode.Asynchronous);
        }
    }
}
