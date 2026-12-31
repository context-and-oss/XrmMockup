using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class UpdateIdInCreatePlugin : DIPlugin
    {
        public UpdateIdInCreatePlugin()
        {
            RegisterStep<Contact, ContactStepService>(EventOperation.Create, ExecutionStage.PostOperation,
                service => service.UpdateLastName);
        }
    }
}
