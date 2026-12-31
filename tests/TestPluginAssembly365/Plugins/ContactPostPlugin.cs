using DG.XrmFramework.BusinessDomain.ServiceContext;
using TestPluginAssembly365.Plugins.ServiceBased;
using XrmPluginCore.Enums;

namespace DG.Some.Namespace
{
    public class ContactPostPlugin : DIPlugin
    {
        public ContactPostPlugin()
        {
            RegisterStep<Contact, ContactStepService>(EventOperation.Create, ExecutionStage.PostOperation,
                service => service.CheckSystemAttributes);
        }
    }
}
