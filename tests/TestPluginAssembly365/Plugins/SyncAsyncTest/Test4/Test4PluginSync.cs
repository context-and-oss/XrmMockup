using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.SyncAsyncTest;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace.Test
{
    public class Test4PluginSync : TestPlugin
    {
        public Test4PluginSync()
        {
            RegisterStep<Contact, ExecutionOrderService>(
                EventOperation.Update,
                ExecutionStage.PostOperation,
                service => service.OnTest4PluginSync)
                .AddFilteredAttributes(x => x.EMailAddress1);
        }
    }
}
