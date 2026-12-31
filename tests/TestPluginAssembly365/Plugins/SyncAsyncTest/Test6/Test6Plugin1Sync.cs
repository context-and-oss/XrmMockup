using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace.Test
{
    public class Test6Plugin1Sync : TestPlugin
    {
        public Test6Plugin1Sync()
        {
            RegisterStep<Contact, ExecutionOrderService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                service => service.OnTest6Plugin1Sync)
                .AddFilteredAttributes(x => x.EMailAddress1);
        }
    }
}
