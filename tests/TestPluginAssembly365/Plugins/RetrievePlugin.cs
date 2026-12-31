using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class RetrievePlugin : DIPlugin
    {
        public RetrievePlugin()
        {
            RegisterStep<Contact, ContactStepService>(EventOperation.Retrieve, ExecutionStage.PostOperation,
                service => service.CheckActive);
        }
    }
}
